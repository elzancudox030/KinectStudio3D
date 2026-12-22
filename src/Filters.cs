using System;
using Microsoft.Kinect;

sealed class Filters
{
    readonly int[] lut=new int[9*256], temp=new int[Sensor.N], previous=new int[Sensor.N];
    readonly int[] xs=new int[640], ys=new int[480], shade=new int[Sensor.N];
    internal readonly int[] IR=new int[256], Depth=new int[4096];
    bool transform, grade, history;
    readonly int[] blurred=new int[Sensor.N];
    readonly double[] gain={1,1,1};
    bool firstAuto;
    Look look;
    internal static int Clamp(int n) { return n<0 ? 0 : n>255 ? 255 : n; }
    static int Rgb(int r,int g,int b) { return (Clamp(r)<<16)|(Clamp(g)<<8)|Clamp(b); }
    static int Mix(int a,int b,int weight) {
        int w=256-weight;
        return ((((a&0xff00ff)*w+(b&0xff00ff)*weight)>>8)&0xff00ff) |
               ((((a&0xff00)*w+(b&0xff00)*weight)>>8)&0xff00);
    }
    static int Ramp(int[] colors,double t) {
        double f=Math.Max(0,Math.Min(1,t))*(colors.Length-1);
        int k=Math.Min(colors.Length-2,(int)f);
        return Mix(colors[k],colors[k+1],(int)Math.Round((f-k)*256));
    }
    internal void Set(Look p)
    {
        look=p; history=false; firstAuto=true;
        int[][] maps={
            new[]{0xffa653,0xffdc70,0x47ebc2,0x209fc7,0x425db0,0x432972},
            new[]{0xfff7c0,0xffa400,0xec372b,0x810c75,0x141022},
            new[]{0xf0ffff,0x59eefa,0x177bbb,0x102343},
            new[]{0xffffff,0x171717},new[]{0xff2349,0xffcf14,0x24ff9a,0x1ac0ff,0x8725cd},
            new[]{p.CloseColor,p.FarColor},new[]{p.CloseColor,p.CloseColor}
        };
        int[][] irMaps={new[]{0,0xffffff},new[]{0x010b06,0x19ad55,0xb9ffcb},
            new[]{0x160a01,0xe88114,0xffefb8},maps[2],maps[1],new[]{p.IRLow,p.IRHigh}};
        for(int i=0;i<Depth.Length;i++) {
            double t=(double)(i-p.Near)/(p.Far-p.Near);
            Depth[i]=Ramp(maps[p.Palette],p.Reverse==1?1-t:t);
        }
        for(int i=0;i<256;i++) IR[i]=Ramp(irMaps[p.IRPalette],i/255.0);
        transform=p.Mirror!=0 || p.Flip!=0 || p.Scale!=100;
        for(int i=0;i<640;i++) xs[i]=Source(i,640,p.Mirror,p.PanX,p.Scale);
        for(int i=0;i<480;i++) ys[i]=640*Source(i,480,p.Flip,p.PanY,p.Scale);
        if(p.Vignette>0) for(int i=0;i<shade.Length;i++) {
            double x=(i%640-319.5)/320,y=(i/640-239.5)/240;
            shade[i]=(int)(p.Vignette*1.28*(x*x+y*y));
        }
        // Fold white balance, tone curve, saturation and hue rotation into nine lookup tables.
        double angle=p.Hue*Math.PI/180, sat=p.Saturation/100.0;
        double c=Math.Cos(angle)*sat, s=Math.Sin(angle)*sat;
        double[,] matrix={
            {.213+.787*c-.213*s,.715-.715*c-.715*s,.072-.072*c+.928*s},
            {.213-.213*c+.143*s,.715+.285*c+.140*s,.072-.072*c-.283*s},
            {.213-.213*c-.787*s,.715-.715*c+.715*s,.072+.928*c+.072*s}
        };
        double[] gains={p.Red/100.0,p.Green/100.0,p.Blue/100.0};
        double[] offsets={p.Warmth*.6+p.Tint*.25,-p.Tint*.5,-p.Warmth*.6+p.Tint*.25};
        grade=false;
        for(int i=0;i<256;i++) {
            double v=Math.Pow(i/255.0,100.0/p.Gamma);
            double l=(v*Math.Pow(2,p.Exposure/10.0)-.5)*p.Contrast/100+.5;
            l=255*l+1.28*p.Brightness+p.Shadows*(1-v)*(1-v)+p.Highlights*v*v;
            for(int col=0;col<3;col++) for(int row=0;row<3;row++) {
                int val=(int)Math.Round((l*gains[col]+offsets[col])*matrix[row,col]*256);
                lut[(row*3+col)*256+i]=val;
                if(val!=(col==row?i*256:0)) grade=true;
            }
        }
    }

    static int Source(int pos,int size,int reverse,int pan,int zoom) {
        int span=size*100/zoom;
        if(reverse!=0) pos=size-pos-1;
        return (size-span)*(pan+100)/200+pos*span/size;
    }

    void AutoCorrect(int[] data)
    {
        int r=0,g=0,b=0,n=0;
        for(int i=0;i<data.Length;i+=47) {
            int v=data[i],red=(v>>16)&255,green=(v>>8)&255,blue=v&255;
            if(red+green+blue<16 || red+green+blue>744) continue;
            r+=red; g+=green; b+=blue; n++;
        }
        if(n<10) return;
        double total=(r+g+b)/3.0;
        double light=look.Target*n/(.213*r+.715*g+.072*b);
        light=1+(Math.Max(.45,Math.Min(2.75,light))-1)*look.AutoLight/100;
        for(int k=0;k<3;k++) {
            double white=total/Math.Max(1,k==0?r:k==1?g:b);
            double factor=light*(1+(Math.Max(.65,Math.Min(1.55,white))-1)*look.AutoWhite/100);
            gain[k]=firstAuto?factor:gain[k]*.92+factor*.08;
        }
        firstAuto=false;
        int a=(int)(256*gain[0]),d=(int)(256*gain[1]),f=(int)(256*gain[2]);
        for(int i=0;i<data.Length;i++) {
            int v=data[i];
            data[i]=Rgb((((v>>16)&255)*a)>>8,(((v>>8)&255)*d)>>8,((v&255)*f)>>8);
        }
    }

    // A separable sliding-window blur keeps the cost independent of the radius.
    static void Box(int[] src,int[] dst,int length,int lines,int stride,int pitch,int radius)
    {
        int width=radius*2+1;
        for(int line=0;line<lines;line++) {
            int start=line*pitch,r=0,g=0,b=0;
            for(int j=-radius;j<=radius;j++) {
                int t=src[start+Math.Max(0,j)*stride];
                r+=(t>>16)&255; g+=(t>>8)&255; b+=t&255;
            }
            for(int j=0;j<length;j++) {
                dst[start+j*stride]=(r/width<<16)|(g/width<<8)|(b/width);
                int old=src[start+Math.Max(0,j-radius)*stride];
                int next=src[start+Math.Min(length-1,j+radius+1)*stride];
                r+=((next>>16)&255)-((old>>16)&255);
                g+=((next>>8)&255)-((old>>8)&255);
                b+=(next&255)-(old&255);
            }
        }
    }
    internal void Apply(int[] data,DepthImagePoint[] mask,bool preScaled=false)
    {
        Look p=look;
        if(p.AutoLight+p.AutoWhite>0) AutoCorrect(data);
        if(grade || p.Invert==1 || p.Levels<256) {
            int levels=p.Levels-1;
            for(int i=0;i<data.Length;i++) {
                int v=data[i], r=(v>>16)&255,g=(v>>8)&255,b=v&255;
                int a=Clamp((lut[r]+lut[256+g]+lut[512+b]+128)>>8);
                int d=Clamp((lut[768+r]+lut[1024+g]+lut[1280+b]+128)>>8);
                int f=Clamp((lut[1536+r]+lut[1792+g]+lut[2048+b]+128)>>8);
                if(levels<255) {
                    a=((a*levels+127)/255)*255/levels;
                    d=((d*levels+127)/255)*255/levels;
                    f=((f*levels+127)/255)*255/levels;
                }
                data[i]=((a<<16)|(d<<8)|f)^(p.Invert==1?0xffffff:0);
            }
        }
        if(p.Temporal>0) {
            if(history) for(int i=0;i<data.Length;i++) data[i]=Mix(data[i],previous[i],p.Temporal*256/100);
            Array.Copy(data,previous,data.Length);
            history=true;
        }
        if(p.Soften>0) Detail(data,-p.Soften);
        if(p.Sharpen>0) Detail(data,p.Sharpen);
        if(mask!=null) {
            if(p.Blur==1) {
                Box(data,temp,640,480,1,640,p.BlurRadius);
                Box(temp,blurred,480,640,640,1,p.BlurRadius);
            }
            for(int i=0;i<data.Length;i++) {
                int z=mask[i].Depth,edge=Math.Min(z-p.MaskNear,p.MaskFar-z);
                int bg=p.Blur==1?blurred[i]:p.Key;
                if(edge<0) data[i]=bg;
                else if(edge<p.Feather) data[i]=Mix(bg,data[i],256*edge/p.Feather);
            }
        }
        if(transform && !preScaled) {
            Array.Copy(data,temp,data.Length);
            for(int y=0;y<480;y++) for(int x=0;x<640;x++) data[y*640+x]=temp[ys[y]+xs[x]];
        }
        if(p.Vignette>0) for(int i=0;i<data.Length;i++) data[i]=Mix(data[i],0,shade[i]);
    }
    void Detail(int[] data,int strength)
    {
        Array.Copy(data,temp,data.Length);
        for(int y=1;y<479;y++) for(int i=y*640+1;i<y*640+639;i++) {
            int mean=Mix(Mix(temp[i-640],temp[i+640],128),Mix(temp[i-1],temp[i+1],128),128);
            int v=temp[i],r=(v>>16)&255,g=(v>>8)&255,b=v&255;
            data[i]=Rgb(r+(r-(mean>>16))*strength/100,
                        g+(g-((mean>>8)&255))*strength/100,b+(b-(mean&255))*strength/100);
        }
    }
}
