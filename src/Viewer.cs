using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.Kinect;

sealed class Viewer : IDisposable
{
    internal readonly int[] Pixels=new int[Sensor.N];
    internal readonly Bitmap Image;
    readonly GCHandle pin;
    readonly Font label=new Font("Segoe UI",12,FontStyle.Bold);
    readonly float[] zbuffer=new float[Sensor.N];
    readonly int[] palette=new int[4096];
    internal Point A=new Point(320,240), B=new Point(-1,-1);
    internal Rectangle Region=new Rectangle(0,0,640,480);
    internal double Yaw, Pitch, Zoom=1;
    internal int Limit=4000;
    internal string Info="";
    internal int Tracked;
    internal Viewer()
    {
        pin=GCHandle.Alloc(Pixels,GCHandleType.Pinned);
        Image=new Bitmap(640,480,640*4,PixelFormat.Format32bppRgb,pin.AddrOfPinnedObject());
        int[] colors={0xffa653,0xffdc70,0x47ebc2,0x209fc7,0x425db0,0x432972};
        for(int i=0;i<palette.Length;i++) {
            double p=Math.Min(4.999,Math.Max(0,i-800)/640.0);
            int k=(int)p;
            for(int shift=0;shift<24;shift+=8) {
                int u=(colors[k]>>shift)&255,v=(colors[k+1]>>shift)&255;
                palette[i]|=((int)(u+(v-u)*(p-k)))<<shift;
            }
        }
    }

    internal void Draw(Sensor s,Mode mode)
    {
        Info="";
        if (mode==Mode.RGB || mode==Mode.Infrared) return;
        if (mode==Mode.Cloud) { Cloud(s); return; }
        for(int i=0;i<Pixels.Length;i++) {
            int z=s.Depth[i].Depth;
            Pixels[i]=s.Depth[i].IsKnownDepth && z<=Limit && z>0 ? palette[z] : 0x0b111d;
        }
        Info=String.Format("{0:N0} puntos válidos",s.Valid);
        if(mode==Mode.Depth) return;
        using(var g=Graphics.FromImage(Image)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(mode==Mode.Scanner) {
                using(var outside=new Region(new Rectangle(0,0,640,480)))
                using(var shade=new SolidBrush(Color.FromArgb(170,4,10,19))) {
                    outside.Exclude(Region);
                    g.FillRegion(shade,outside);
                }
                g.DrawRectangle(Pens.White,Region.X,Region.Y,Region.Width-1,Region.Height-1);
                Info=Region.Width+" × "+Region.Height+" px de recorte";
            }
            if(mode==Mode.Measure) Measure(g,s);
            if(mode==Mode.Skeleton) Skeletons(g,s);
        }
    }

    internal static double Distance(SkeletonPoint a,SkeletonPoint b)
    {
        double x=a.X-b.X,y=a.Y-b.Y,z=a.Z-b.Z;
        return Math.Sqrt(x*x+y*y+z*z);
    }

    void Measure(Graphics g,Sensor s)
    {
        bool pair=B.X>=0;
        if(pair) using(var pen=new Pen(Color.White,2)) g.DrawLine(pen,A,B);
        var a=s.XYZ[A.X+640*A.Y];
        Info=a.Z>0 ? String.Format("A · profundidad {0:F3} m",a.Z) : "A · sin lectura";
        Marker(g,A,"A");
        if(pair) {
            var b=s.XYZ[B.X+640*B.Y];
            Marker(g,B,"B");
            if (a.Z>0 && b.Z>0) Info=String.Format("A ↔ B   {0:F1} cm",100*Distance(a,b));
            else Info="Sin datos en A o B";
        }
        g.FillRectangle(Brushes.Black,12,432,280,36);
        g.DrawString(Info,label,Brushes.White,21,438);
    }
    void Marker(Graphics g,Point point,string name)
    {
        int x=point.X,y=point.Y;
        g.FillEllipse(Brushes.Black,x-8,y-8,16,16);
        g.DrawEllipse(Pens.White,x-8,y-8,16,16);
        g.FillEllipse(Brushes.White,x-3,y-3,6,6);
        int tx=x>595?x-32:x+10, ty=Math.Max(0,y-26);
        g.FillRectangle(Brushes.Black,tx,ty,22,24);
        g.DrawString(name,label,Brushes.White,tx+1,ty);
    }

    // The SDK enumerates HipCenter, Spine, ShoulderCenter, Head, then
    // the left/right arms and left/right legs. Each entry is a joint's parent.
    static readonly int[] Parent={-1,0,1,2,2,4,5,6,2,8,9,10,0,12,13,14,0,16,17,18};
    void Skeletons(Graphics g,Sensor s)
    {
        Tracked=0;
        using(var line=new Pen(Color.White,4))
        using(var inferred=new Pen(Color.FromArgb(185,255,219,116),2)) {
            foreach(var body in s.Bodies) {
                if(body==null || body.TrackingState!=SkeletonTrackingState.Tracked) continue;
                Tracked++;
                var joints=new Point[20];
                for(int i=0;i<20;i++) {
                    var j=body.Joints[(JointType)i];
                    if(j.TrackingState==JointTrackingState.NotTracked) continue;
                    var p=s.Device.CoordinateMapper.MapSkeletonPointToDepthPoint(j.Position,Sensor.DepthFormat);
                    joints[i]=new Point(p.X,p.Y);
                    int parent=Parent[i];
                    if (parent>=0 && body.Joints[(JointType)parent].TrackingState!=JointTrackingState.NotTracked) {
                        bool strong=j.TrackingState==JointTrackingState.Tracked &&
                                    body.Joints[(JointType)parent].TrackingState==JointTrackingState.Tracked;
                        g.DrawLine(strong?line:inferred,joints[i],joints[parent]);
                    }
                    g.FillEllipse(Brushes.OrangeRed,p.X-5,p.Y-5,10,10);
                }
            }
        }
        Info=Tracked==0?"Entra de cuerpo entero en el plano":"Cuerpos seguidos · "+Tracked;
    }

    void Cloud(Sensor s)
    {
        double cy=Math.Cos(Yaw),sy=Math.Sin(Yaw),cp=Math.Cos(Pitch),sp=Math.Sin(Pitch);
        int n=0;
        double center=0;
        for(int i=0;i<Pixels.Length;i++) {
            Pixels[i]=0x0a101b;
            zbuffer[i]=float.MaxValue;
            if (s.XYZ[i].Z>0 && s.XYZ[i].Z*1000<=Limit) {center+=s.XYZ[i].Z; n++;}
        }
        if(n==0) {Info="Sin puntos en el rango"; return;}
        center/=n;
        double scale=520*Zoom/center;
        for(int y=0;y<480;y+=2) for(int x=0;x<640;x+=2) {
            int i=y*640+x;
            var p=s.XYZ[i];
            if(!(p.Z>0 && p.Z*1000<=Limit)) continue;
            double u=p.X*cy+(p.Z-center)*sy, v=(p.Z-center)*cy-p.X*sy;
            int a=(int)(320+u*scale), b=(int)(240-(p.Y*cp-v*sp)*scale);
            if(a<0 || a>=639 || b<0 || b>=479) continue;
            int k=b*640+a;
            float z=(float)(p.Y*sp+v*cp);
            if(z>=zbuffer[k]) continue;
            zbuffer[k]=z;
            Pixels[k]=Pixels[k+1]=Pixels[k+640]=Pixels[k+641]=palette[s.Depth[i].Depth];
        }
        Info=String.Format("{0:N0} puntos  ·  {1:F1}×",n,Zoom);
    }

    public void Dispose() { Image.Dispose(); pin.Free(); label.Dispose(); }
}
