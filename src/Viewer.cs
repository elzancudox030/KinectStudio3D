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
    readonly Filters filters=new Filters();
    Look p;
    internal void Configure(Look options) {
        p=options;
        Limit=p.Far;
        filters.Set(p);
        Yaw=p.Yaw*Math.PI/180; Pitch=p.Pitch*Math.PI/180; Zoom=p.Zoom/100.0;
    }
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
        Configure(new Look());
    }
    internal void Draw(Sensor s,Mode mode)
    {
        if(mode==Mode.Infrared && p.IRPalette!=0)
            for(int i=0;i<Pixels.Length;i++) Pixels[i]=filters.IR[Pixels[i]&255];
        Render(s,mode);
        filters.Apply(Pixels,s.Mask,s.HD);
    }

    void Render(Sensor s,Mode mode)
    {
        Info="";
        if (mode==Mode.RGB || mode==Mode.Infrared) return;
        if (mode==Mode.Cloud) { Cloud(s); return; }
        int count=0;
        for(int i=0;i<Pixels.Length;i++) {
            int z=s.Depth[i].Depth;
            bool valid=s.Depth[i].IsKnownDepth && z<=Limit && z>=p.Near;
            if(valid) count++;
            Pixels[i]=valid && (mode!=Mode.Skeleton || p.ShowDepth!=0) ? filters.Depth[z] : p.Background;
        }
        Info=String.Format("{0:N0} puntos válidos",count);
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

    string FormatLength(double m) {
        switch(p.Unit) {
            case 0: return String.Format("{0:F0} mm",m*1000);
            case 1: return String.Format("{0:F1} cm",m*100);
            case 2: return String.Format("{0:F3} m",m);
            default: return String.Format("{0:F2} in",m/0.0254);
        }
    }
    bool ValidZ(float z) {return z*1000>=p.Near && z*1000<=Limit;}
    void Measure(Graphics g,Sensor s)
    {
        bool pair=B.X>=0;
        if(pair) using(var pen=new Pen(Look.Paint(p.Marker),p.Line)) g.DrawLine(pen,A,B);
        var a=s.XYZ[A.X+640*A.Y];
        Info=ValidZ(a.Z) ? "A · profundidad "+FormatLength(a.Z) : "A · sin lectura";
        Marker(g,A,"A");
        if(pair) {
            var b=s.XYZ[B.X+640*B.Y];
            Marker(g,B,"B");
            if (ValidZ(a.Z) && ValidZ(b.Z)) Info="A ↔ B   "+FormatLength(Distance(a,b));
            else Info="Sin datos en A o B";
        }
        if(p.ShowValue==0) return;
        g.FillRectangle(Brushes.Black,12,432,280,36);
        g.DrawString(Info,label,Brushes.White,21,438);
    }
    void Marker(Graphics g,Point point,string name)
    {
        int x=point.X,y=point.Y;
        g.FillEllipse(Brushes.Black,x-8,y-8,16,16);
        using(var ring=new Pen(Look.Paint(p.Marker),2)) g.DrawEllipse(ring,x-8,y-8,16,16);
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
        using(var line=new Pen(Look.Paint(p.Bone),p.Width))
        using(var dot=new SolidBrush(Look.Paint(p.Joint)))
        using(var inferred=new Pen(Look.Paint(p.Estimated),Math.Max(1,p.Width/2))) {
            foreach(var body in s.Bodies) {
                if(body==null || body.TrackingState!=SkeletonTrackingState.Tracked) continue;
                Tracked++;
                var joints=new Point[20];
                for(int i=0;i<20;i++) {
                    var j=body.Joints[(JointType)i];
                    if(j.TrackingState==JointTrackingState.NotTracked) continue;
                    var pos=s.Device.CoordinateMapper.MapSkeletonPointToDepthPoint(j.Position,Sensor.DepthFormat);
                    joints[i]=new Point(pos.X,pos.Y);
                    int parent=Parent[i];
                    if (parent>=0 && body.Joints[(JointType)parent].TrackingState!=JointTrackingState.NotTracked) {
                        bool strong=j.TrackingState==JointTrackingState.Tracked &&
                                    body.Joints[(JointType)parent].TrackingState==JointTrackingState.Tracked;
                        g.DrawLine(strong?line:inferred,joints[i],joints[parent]);
                    }
                    if(p.Radius>0) g.FillEllipse(dot,pos.X-p.Radius,pos.Y-p.Radius,2*p.Radius,2*p.Radius);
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
            Pixels[i]=p.Background;
            zbuffer[i]=float.MaxValue;
            if (ValidZ(s.XYZ[i].Z)) {center+=s.XYZ[i].Z; n++;}
        }
        if(n==0) {Info="Sin puntos en el rango"; return;}
        center/=n;
        double scale=520*Zoom/center;
        for(int y=0;y<480;y+=p.Density) for(int x=0;x<640;x+=p.Density) {
            int i=y*640+x;
            var point=s.XYZ[i];
            if(!ValidZ(point.Z)) continue;
            double u=point.X*cy+(point.Z-center)*sy, v=(point.Z-center)*cy-point.X*sy;
            int a=(int)(320+u*scale), b=(int)(240-(point.Y*cp-v*sp)*scale);
            if(a<0 || a>640-p.Dot || b<0 || b>480-p.Dot) continue;
            float z=(float)(point.Y*sp+v*cp);
            int color=filters.Depth[s.Depth[i].Depth];
            for(int dy=0;dy<p.Dot;dy++) for(int dx=0;dx<p.Dot;dx++) {
                int k=(b+dy)*640+a+dx;
                if(z>=zbuffer[k]) continue;
                zbuffer[k]=z;
                Pixels[k]=color;
            }
        }
        Info=String.Format("{0:N0} puntos  ·  {1:F1}×",n,Zoom);
    }

    public void Dispose() { Image.Dispose(); pin.Free(); label.Dispose(); }
}
