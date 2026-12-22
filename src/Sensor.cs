using System;
using System.Drawing;
using Microsoft.Kinect;

enum Mode { RGB, Infrared, Depth, Skeleton, Cloud, Scanner, Measure }

sealed class Sensor : IDisposable
{
    internal const int N=640*480;
    internal const DepthImageFormat DepthFormat=DepthImageFormat.Resolution640x480Fps30;
    readonly byte[] color=new byte[4*N], infrared=new byte[2*N];
    readonly int[] histogram=new int[256];
    internal readonly DepthImagePixel[] Depth=new DepthImagePixel[N];
    internal readonly SkeletonPoint[] XYZ=new SkeletonPoint[N];
    internal readonly Skeleton[] Bodies=new Skeleton[6];
    internal KinectSensor Device { get; private set; }
    int stream=-1;
    int low,high;
    long lastBody;
    internal int Valid { get; private set; }

    internal void Start(Mode mode)
    {
        int next=mode==Mode.RGB?0:mode==Mode.Infrared?1:mode==Mode.Skeleton?3:2;
        if (next==stream && Device!=null && Device.IsRunning) return;
        Dispose();
        foreach(var k in KinectSensor.KinectSensors)
            if (k.Status==KinectStatus.Connected) { Device=k; break; }
        if (Device==null) throw new InvalidOperationException("Sin Kinect. Revisa el USB y la corriente.");
        if (next<2)
            Device.ColorStream.Enable(next==0 ? ColorImageFormat.RgbResolution640x480Fps30
                                               : ColorImageFormat.InfraredResolution640x480Fps30);
        else {
            Device.DepthStream.Enable(DepthFormat);
            if (next==3) Device.SkeletonStream.Enable();
        }
        Device.Start();
        stream=next;
        high=low=0;
        lastBody=0;
        Valid=0;
    }

    internal bool Read(Mode mode,int[] pixels,int timeout)
    {
        if (stream<2) {
            using(var frame=Device.ColorStream.OpenNextFrame(timeout)) {
                if(frame==null) return false;
                if(stream==0) {
                    frame.CopyPixelDataTo(color);
                    Buffer.BlockCopy(color,0,pixels,0,color.Length);
                } else {
                    frame.CopyPixelDataTo(infrared);
                    RenderIR(pixels);
                }
                return true;
            }
        }
        using(var frame=Device.DepthStream.OpenNextFrame(timeout)) {
            if(frame==null) return false;
            frame.CopyDepthImagePixelDataTo(Depth);
            int valid=0;
            for(int i=0;i<N;i++) if (Depth[i].IsKnownDepth) valid++;
            Valid=valid;
            if (mode==Mode.Cloud || mode==Mode.Measure || mode==Mode.Scanner) {
                Device.CoordinateMapper.MapDepthFrameToSkeletonFrame(DepthFormat,Depth,XYZ);
                for(int i=0;i<N;i++) if (!Depth[i].IsKnownDepth) XYZ[i]=default(SkeletonPoint);
            }
            if (stream==3) {
                using(var skeleton=Device.SkeletonStream.OpenNextFrame(0)) {
                    if(skeleton!=null) {
                        skeleton.CopySkeletonDataTo(Bodies);
                        lastBody=frame.Timestamp;
                    } else if (frame.Timestamp-lastBody>300) Array.Clear(Bodies,0,Bodies.Length);
                }
            }
        }
        return true;
    }

    // IR is a monochrome 16-bit little-endian stream. Smooth the percentile
    // bounds to keep dark scenes legible without abrupt gain changes.
    void RenderIR(int[] pixels)
    {
        Array.Clear(histogram,0,256);
        for(int i=1;i<infrared.Length;i+=8) histogram[infrared[i]]++;
        int a=0,b=255,k=N/200;
        while(a<254 && (k-=histogram[a])>0) a++;
        k=N/400;
        while(b>0 && (k-=histogram[b])>0) b--;
        b=Math.Max(a+2,b+1);
        low=high==0?a*256:(7*low+a*256)/8;
        high=high==0?b*256:(7*high+b*256)/8;
        int range=Math.Max(256,high-low);
        for(int i=0;i<N;i++) {
            int sample=infrared[2*i]+256*infrared[2*i+1];
            int gray=Math.Min(255,Math.Max(0,(sample-low)*255/range));
            pixels[i]=gray*0x10101;
        }
    }

    public void Dispose()
    {
        stream=-1;
        if(Device==null) return;
        if(Device.IsRunning) Device.Stop();
        if(Device.SkeletonStream.IsEnabled) Device.SkeletonStream.Disable();
        if(Device.ColorStream.IsEnabled) Device.ColorStream.Disable();
        if(Device.DepthStream.IsEnabled) Device.DepthStream.Disable();
        Device=null;
        Array.Clear(Bodies,0,Bodies.Length);
    }
}
