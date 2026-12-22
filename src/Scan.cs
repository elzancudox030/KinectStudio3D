using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using Microsoft.Kinect;

// Grid vertices retain the SDK's calibrated X,Y in mm. +Z points out of the screen.
sealed class Scan
{
    internal struct Vertex {
        internal float X, Y, Z;
        internal Vertex(float x, float y, float z) { X=x; Y=y; Z=z; }
        public override string ToString() {
            return String.Format(CultureInfo.InvariantCulture, "{0:F3} {1:F3} {2:F3}", X, Y, Z);
        }
    }
    internal struct Face {
        internal int A,B,C;
        internal Face(int a,int b,int c) { A=a; B=b; C=c; }
    }

    internal readonly List<Vertex> Points = new List<Vertex>();
    internal readonly List<Face> Faces = new List<Face>();
    readonly int[] grid;
    readonly int width, height;
    float far;
    readonly int jump,baseHeight,relief;
    internal Scan(SkeletonPoint[] xyz, Rectangle region, int limit, int step, int near=800, int maxJump=45, int thickness=3, int heightPercent=100)
    {
        jump=maxJump; baseHeight=thickness; relief=heightPercent;
        width = (region.Width + step - 1) / step;
        height = (region.Height + step - 1) / step;
        grid = new int[width * height];
        for (int i=0; i<grid.Length; i++) {
            int x=region.Left + (i%width)*step, y=region.Top + (i/width)*step;
            SkeletonPoint p=xyz[y*640+x];
            grid[i]=-1;
            if (!(p.Z * 1000 >= near && p.Z * 1000 <= limit) || float.IsInfinity(p.X) || float.IsInfinity(p.Y)
                || float.IsNaN(p.X) || float.IsNaN(p.Y)) continue;
            far=Math.Max(far, p.Z*1000);
            grid[i]=Points.Count;
            Points.Add(new Vertex(p.X*1000, p.Y*1000, -p.Z*1000));
            if (i%width==0 || i<width) continue;
            int a=grid[i-width-1], b=grid[i-width], c=grid[i-1], d=grid[i];
            Surface(a,c,d);
            Surface(a,d,b);
        }
    }

    void Surface(int a,int b,int c)
    {
        if (a<0 || b<0 || c<0) return;
        Vertex u=Points[a], v=Points[b], w=Points[c];
        if (Math.Max(u.Z,Math.Max(v.Z,w.Z))-Math.Min(u.Z,Math.Min(v.Z,w.Z))>jump) return;
        float cross=(v.X-u.X)*(w.Y-u.Y)-(v.Y-u.Y)*(w.X-u.X);
        if (Math.Abs(cross)>0.001f) Faces.Add(cross>0 ? new Face(a,b,c) : new Face(a,c,b));
    }

    internal void Save(string path)
    {
        if (Points.Count==0) throw new InvalidOperationException("No hay puntos en el recorte.");
        string ext=Path.GetExtension(path).ToLowerInvariant();
        if (ext!=".obj" && ext!=".ply" && ext!=".stl")
            throw new InvalidOperationException("Elige OBJ, PLY o STL.");
        if (ext==".obj" && Faces.Count==0)
            throw new InvalidOperationException("La selección solo contiene puntos sueltos. Usa PLY.");
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            if (ext==".stl") Relief(tmp);
            else using (var file = new StreamWriter(tmp)) {
                bool ply=ext==".ply";
                if (ply) {
                    file.WriteLine("ply\nformat ascii 1.0\ncomment units mm");
                    file.WriteLine("element vertex "+Points.Count);
                    file.WriteLine("property float x\nproperty float y\nproperty float z");
                    file.WriteLine("element face "+Faces.Count);
                    file.WriteLine("property list uchar int vertex_indices\nend_header");
                } else file.WriteLine("# Kinect Studio 3D | mm");
                foreach (Vertex p in Points) file.WriteLine((ply?"":"v ")+p);
                int k=ply?0:1;
                foreach (Face f in Faces) file.WriteLine("{0} {1} {2} {3}",ply?"3":"f",f.A+k,f.B+k,f.C+k);
            }
            if (File.Exists(path)) File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        } finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    // Single-view bas-relief. Project onto a regular lattice to prevent camera
    // perspective folds. Missing samples are explicitly part of the backing.
    void Relief(string path)
    {
        if (width<2 || height<2) throw new InvalidOperationException("Recorte demasiado pequeño.");
        double total=0;
        int count=0;
        for(int i=1;i<grid.Length;i++) {
            if (i%width==0 || grid[i]<0 || grid[i-1]<0) continue;
            Vertex a=Points[grid[i-1]], b=Points[grid[i]];
            if (Math.Abs(a.Z-b.Z)>5) continue;
            total+=Math.Abs(a.X-b.X);
            count++;
        }
        if (count==0 || total<0.001) throw new InvalidOperationException("Faltan muestras contiguas. Amplía el recorte.");
        float spacing=(float)(total/count);
        int n=grid.Length;
        var v=new Vertex[n*2];
        for(int i=0;i<n;i++) {
            float x=(i%width)*spacing, y=(height-1-i/width)*spacing;
            v[i]=new Vertex(x,y,baseHeight+(grid[i]<0?0:(far+Points[grid[i]].Z)*relief/100f));
            v[i+n]=new Vertex(x,y,0);
        }
        using(var w=new BinaryWriter(File.Create(path))) {
            w.Write(new byte[80]);
            w.Write(4*(width-1)*(height-1)+4*(width+height-2));
            for(int y=0;y<height-1;y++)
                for(int x=0;x<width-1;x++) {
                    int a=y*width+x, b=a+1, c=a+width, d=c+1;
                    Triangle(w,v[a],v[c],v[d]); Triangle(w,v[a],v[d],v[b]);
                    Triangle(w,v[n+a],v[n+d],v[n+c]); Triangle(w,v[n+a],v[n+b],v[n+d]);
                    if (x==0) Wall(w,v,n,a,c);
                    if (x==width-2) Wall(w,v,n,d,b);
                    if (y==0) Wall(w,v,n,b,a);
                    if (y==height-2) Wall(w,v,n,c,d);
                }
        }
    }
    static void Wall(BinaryWriter w,Vertex[] v,int n,int a,int b) {
        Triangle(w,v[b],v[a],v[a+n]); Triangle(w,v[b],v[a+n],v[b+n]);
    }
    static void Write(BinaryWriter w,Vertex a) { w.Write(a.X); w.Write(a.Y); w.Write(a.Z); }
    static void Triangle(BinaryWriter w,Vertex a,Vertex b,Vertex c) {
        float x=b.X-a.X,y=b.Y-a.Y,z=b.Z-a.Z, u=c.X-a.X,v=c.Y-a.Y,t=c.Z-a.Z;
        float i=y*t-z*v,j=z*u-x*t,k=x*v-y*u;
        float len=(float)Math.Sqrt(i*i+j*j+k*k);
        Write(w,new Vertex(i/len,j/len,k/len));
        Write(w,a); Write(w,b); Write(w,c); w.Write((ushort)0);
    }
}
