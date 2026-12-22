using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Threading;
using Microsoft.Kinect;

static class Tests
{
    static void Check(bool ok,string test) { if(!ok) throw new Exception(test); }

    static void CheckSolid(string name)
    {
        var edges=new Dictionary<string,int>();
        using(var file=new BinaryReader(File.OpenRead(name))) {
            file.ReadBytes(80);
            int faces=file.ReadInt32();
            Check(faces>0 && file.BaseStream.Length==84+faces*50,"STL size");
            for(int i=0;i<faces;i++) {
                var normal=new[]{file.ReadSingle(),file.ReadSingle(),file.ReadSingle()};
                Check(Math.Abs(normal.Sum(x=>x*x)-1)<0.001,"STL normal");
                var v=new string[3];
                for(int j=0;j<3;j++) v[j]=BitConverter.ToString(file.ReadBytes(12));
                for(int j=0;j<3;j++) {
                    string p=v[j]+v[(j+1)%3];
                    Check(!edges.ContainsKey(p),"Duplicate directed edge");
                    edges[p]=1;
                }
                file.ReadUInt16();
            }
        }
        foreach(var e in edges.Keys) Check(edges.ContainsKey(e.Substring(35)+e.Substring(0,35)),"STL hole");
    }

    static void Geometry()
    {
        var xyz=new SkeletonPoint[Sensor.N];
        for(int y=0;y<5;y++) for(int x=0;x<6;x++)
            xyz[y*640+x]=new SkeletonPoint {X=x*0.01f,Y=-y*0.01f,Z=1+x*0.001f};
        xyz[641]=default(SkeletonPoint);
        xyz[642].Z=3;
        var scan=new Scan(xyz,new Rectangle(0,0,6,5),2000,1);
        Check(scan.Points.Count==28 && scan.Faces.Count>0,"Depth clipping");
        Check(Math.Abs(Viewer.Distance(xyz[0],xyz[640])-0.01)<1e-5,"Distance");
        string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        try {
            scan.Save(tmp+".ply"); scan.Save(tmp+".obj"); scan.Save(tmp+".stl");
            Check(File.ReadAllText(tmp+".ply").Contains("element vertex 28"),"PLY");
            Check(File.ReadLines(tmp+".obj").Count(l=>l.StartsWith("f "))==scan.Faces.Count,"OBJ");
            CheckSolid(tmp+".stl");
        } finally { foreach (string ext in new[]{".ply",".obj",".stl"}) File.Delete(tmp+ext); }
    }

    static void Output()
    {
        string id="Test-"+Guid.NewGuid();
        using(var cam=new VirtualCamera(id))
        using(var map=MemoryMappedFile.OpenExisting(id))
        using(var view=map.CreateViewAccessor()) {
            var data=new int[Sensor.N];
            for(int i=0;i<data.Length;i++) data[i]=0xff0000;
            for(int i=1;i<=4;i++) cam.Send(data,i*33333333L);
            Check(view.ReadInt32(4)==4 && view.ReadInt32(8)==2,"Queue");
            int offset=view.ReadInt32(16)+32;
            Check(view.ReadByte(offset)==82 && view.ReadByte(offset+Sensor.N+1)==240,"Red NV12");
        }
    }

    static void Hardware()
    {
        using(var s=new Sensor())
        using(var v=new Viewer())
        using(var test=new VirtualCamera("KinectTest-"+Guid.NewGuid())) {
            foreach(Mode m in new[]{Mode.RGB,Mode.Infrared,Mode.Depth,Mode.Measure,Mode.Cloud,Mode.Scanner,Mode.Skeleton,Mode.RGB}) {
                try {
                    s.Start(m);
                    int frames=0;
                    for(int i=0;i<60 && frames<15;i++) {
                        if (!s.Read(m,v.Pixels,200)) continue;
                        v.Draw(s,m);
                        test.Send(v.Pixels,frames*33333333L);
                        frames++;
                    }
                    int colors=v.Pixels.Where((p,i)=>i%101==0).Distinct().Count();
                    Console.WriteLine("{0}: frames={1} colors={2} valid={3} {4}",m,frames,colors,s.Valid,v.Info);
                    Check(frames>0 && colors>1,"Empty frame");
                    if (m==Mode.Scanner) {
                        var scan=new Scan(s.XYZ,v.Region,4000,2);
                        Check(scan.Points.Count>0,"Scan");
                        Console.WriteLine("Mesh: {0} points, {1} faces",scan.Points.Count,scan.Faces.Count);
                    }
                } catch (Exception ex) { Console.WriteLine(m+" "+ex.ToString()); Environment.ExitCode=1; }
            }
        }
    }
    [STAThread] static void Main(string[] args) {
        Geometry();
        Output();
        Console.WriteLine("Geometry, STL topology, measurement and NV12 tests passed");
        if(args.Contains("--icon")) {
            using(var icon=Studio.CameraIcon())
            using(var file=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"camera.ico")))
                icon.Save(file);
        }
        if(args.Contains("--sensor")) Hardware();
        if(args.Contains("--window")) Studio.TestWindow();
    }
}

partial class Studio
{
    // Exercise the real message loop with a private video queue. No call receives test frames.
    internal static void TestWindow()
    {
        System.Windows.Forms.Application.EnableVisualStyles();
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset))
        using(var app=new Studio(signal,"StudioTest-"+Guid.NewGuid()))
        using(var check=new System.Windows.Forms.Timer {Interval=250}) {
            app.notified=true;
            int phase=0, attempts=0;
            long before=0;
            check.Tick+=delegate {
                try {
                    if(++attempts>80) throw new Exception("Timeout "+phase+" "+app.hint.Text);
                    if(!app.active) throw new Exception(app.hint.Text);
                    if(!app.ready || app.camera==null) return;
                    if(phase==0) {
                        before=app.lastSent;
                        app.Close();
                        if(app.Visible || !app.tray.Visible) throw new Exception("Tray");
                    } else if(phase==1) {
                        if(app.lastSent<=before) return;
                        signal.Set();
                    } else if(phase==2) {
                        if(!app.Visible) return;
                        Console.WriteLine("Tray, background frames and restore OK");
                        app.tabs[5].PerformClick();
                    } else if(phase==3) {
                        app.capture.PerformClick();
                        if(!app.frozen || !app.save.Enabled) throw new Exception("Capture");
                        app.capture.PerformClick();
                        app.pause.PerformClick();
                        if(app.active || app.camera!=null) throw new Exception("Power");
                        app.pause.PerformClick();
                    } else {
                        Console.WriteLine("Capture, pause and resume OK");
                        check.Stop();
                        app.ExitStudio();
                    }
                    phase++;
                } catch(Exception ex) {
                    Console.WriteLine(ex);
                    Environment.ExitCode=1;
                    check.Stop();
                    app.ExitStudio();
                }
            };
            check.Start();
            System.Windows.Forms.Application.Run(app);
        }
    }
}
