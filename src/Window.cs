using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Studio : Form
{
    static readonly Color Mint=Color.FromArgb(105,235,195), Ink=Color.FromArgb(15,22,35),
        PanelColor=Color.FromArgb(26,37,54), Muted=Color.FromArgb(172,190,213);
    static readonly string[] Names={"Cámara RGB","Infrarrojo","Profundidad","Esqueleto","Nube de puntos","Escáner 3D","Medición"};
    static readonly string[] Tips={
        "Elige OBS Virtual Camera en Discord. Puedes cerrar esta ventana y seguir en la llamada.",
        "Luz infrarroja reflejada. Usa Ajustes para elegir el rango de brillo y la paleta.",
        "En Ajustes puedes elegir la paleta, el color sin lectura y el intervalo de distancias.",
        "Colócate de pie a unos 2 m, con el cuerpo entero a la vista. Las líneas finas son estimaciones.",
        "Arrastra para girar y usa la rueda para acercar. Doble clic para restablecer la vista.",
        "Arrastra para recortar. Doble clic para borrar el recorte. Ajusta el fondo y mantén quieto el objeto.",
        "Haz clic para medir la profundidad en A. Otro clic mide la distancia entre A y B. Clic derecho para borrar."
    };
    readonly PictureBox screen=new PictureBox();
    readonly Button[] tabs=new Button[7];
    readonly ToolStripMenuItem[] choices=new ToolStripMenuItem[7];
    readonly NotifyIcon tray=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly NumericUpDown cutoff=new NumericUpDown();
    ToolStripMenuItem power;
    Label headline, fps, hint, info, output, range;
    Button pause, capture, save;
    Point origin;
    bool dragging,first=true;
    double startYaw,startPitch;

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    internal static Icon CameraIcon()
    {
        using(var bmp=new Bitmap(32,32))
        using(var g=Graphics.FromImage(bmp))
        using(var brush=new SolidBrush(Mint))
        using(var dark=new SolidBrush(Ink)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillEllipse(dark,0,0,32,32);
            g.FillRectangle(brush,3,10,26,12);
            g.FillEllipse(dark,6,12,8,8);
            g.FillEllipse(dark,17,13,6,6);
            g.FillRectangle(brush,13,23,6,3);
            IntPtr raw=bmp.GetHicon();
            try { using(var icon=Icon.FromHandle(raw)) return (Icon)icon.Clone(); }
            finally { DestroyIcon(raw); }
        }
    }

    Label Caption(string text,int x,int y,int w,int h,float size,Color color,bool bold)
    {
        var l=new Label {Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=color,
            TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)};
        Controls.Add(l);
        return l;
    }
    Button ActionButton(string title,int x,int y,int w,int h,Action action)
    {
        var b=new Button {Text=title,Bounds=new Rectangle(x,y,w,h),FlatStyle=FlatStyle.Flat,
            BackColor=PanelColor,ForeColor=Color.White,Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
        b.FlatAppearance.BorderSize=0;
        b.Click+=delegate {action();};
        Controls.Add(b);
        return b;
    }

    void LayoutWindow()
    {
        Text="Kinect Studio 3D";
        StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        BackColor=Ink;
        Font=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
        ClientSize=new Size(910,644);
        Icon=CameraIcon();
        Caption("Kinect Studio",20,14,172,32,24,Color.White,true);
        Caption("3D",180,14,46,32,24,Mint,true);
        Caption("XBOX 360    /    SENSOR V1",22,46,210,18,11,Muted,true);
        headline=Caption("",248,12,360,40,24,Color.White,true);
        fps=Caption("",618,12,270,40,14,Muted,false);
        fps.TextAlign=ContentAlignment.MiddleRight;
        var open=menu.Items.Add("Abrir Kinect Studio 3D");
        open.Click+=delegate {Restore();};
        menu.Items.Add(new ToolStripSeparator());
        for(int i=0;i<Names.Length;i++) {
            int id=i;
            tabs[i]=ActionButton("   0"+(i+1)+"     "+Names[i],20,82+47*i,208,40,delegate {SelectMode((Mode)id);});
            tabs[i].TextAlign=ContentAlignment.MiddleLeft;
            choices[i]=new ToolStripMenuItem(Names[i]);
            choices[i].Click+=delegate {SelectMode((Mode)id);};
            menu.Items.Add(choices[i]);
        }
        menu.Items.Add(new ToolStripSeparator());
        power=new ToolStripMenuItem("Apagar el sensor");
        power.Click+=delegate {Toggle();};
        menu.Items.Add(power);
        menu.Items.Add("Salir y apagar",null,delegate {ExitStudio();});
        tray.Icon=Icon;
        tray.Text=Text;
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=delegate(object sender,MouseEventArgs e){ if(e.Button==MouseButtons.Left) Restore(); };
        tray.Visible=true;
        screen.Bounds=new Rectangle(248,62,640,480);
        screen.BackColor=Color.Black;
        Controls.Add(screen);
        screen.MouseDown+=MouseStart;
        screen.MouseMove+=MouseDrag;
        screen.MouseUp+=delegate {dragging=false;};
        MouseWheel+=delegate(object sender,MouseEventArgs e) {
            if(screen.ClientRectangle.Contains(screen.PointToClient(Cursor.Position))) ZoomCloud(e.Delta);
        };
        screen.DoubleClick+=delegate {
            if(mode==Mode.Cloud) {view.Yaw=view.Pitch=0;view.Zoom=1;StorePose();}
            if(mode==Mode.Scanner && !frozen) {view.Region=new Rectangle(0,0,640,480);dragging=false;}
        };
        Caption("SALIDA DE VÍDEO",22,422,208,20,11,Muted,true);
        output=Caption("Conectando…",20,444,216,44,14,Mint,true);
        pause=ActionButton("Apagar sensor",20,497,208,39,Toggle);
        ActionButton("Ocultar en la bandeja",20,544,208,36,MinimizeToTray);
        var exit=ActionButton("Salir y apagar",20,588,208,36,ExitStudio);
        exit.ForeColor=Color.FromArgb(255,177,171);
        hint=Caption("",248,549,640,40,14,Muted,false);
        info=Caption("",248,591,304,34,14,Mint,true);
        range=Caption("Fondo (mm)",516,591,86,34,13,Muted,false);
        cutoff.SetBounds(605,598,78,30);
        cutoff.Minimum=850;
        cutoff.Maximum=4000;
        cutoff.Increment=50;
        cutoff.Value=4000;
        cutoff.BackColor=PanelColor;
        cutoff.ForeColor=Color.White;
        cutoff.ValueChanged+=delegate {
            if(mode==Mode.Scanner && Current.Far!=(int)cutoff.Value) {
                Current.Far=(int)cutoff.Value;
                Changed("Far");
            }
        };
        Controls.Add(cutoff);
        capture=ActionButton("Capturar",690,590,94,36,CaptureScan);
        save=ActionButton("Exportar",791,590,97,36,Export);
        save.BackColor=Mint;
        save.ForeColor=Ink;
        FormClosing+=delegate(object sender,FormClosingEventArgs e) {
            if (!exiting && e.CloseReason==CloseReason.UserClosing) {e.Cancel=true;MinimizeToTray();}
        };
        Resize+=delegate { if(WindowState==FormWindowState.Minimized) MinimizeToTray(); };
    }

    void ZoomCloud(int delta)
    {
        if(mode==Mode.Cloud) {
            view.Zoom=Math.Max(0.2,Math.Min(7,view.Zoom*Math.Pow(1.12,delta/120.0)));
            StorePose();
        }
    }
    void MouseStart(object sender,MouseEventArgs e)
    {
        if (mode==Mode.Measure) {
            if(e.Button==MouseButtons.Right) {
                first=true;view.A=new Point(320,240);view.B=new Point(-1,-1);
            } else {
                if(first) {view.A=e.Location;view.B=new Point(-1,-1);}
                else view.B=e.Location;
                first=!first;
            }
        }
        if(e.Button==MouseButtons.Left && (mode==Mode.Cloud || (mode==Mode.Scanner && !frozen))) {
            dragging=true; origin=e.Location;
            startYaw=view.Yaw; startPitch=view.Pitch;
        }
    }
    void MouseDrag(object sender,MouseEventArgs e)
    {
        if(!dragging || e.Button!=MouseButtons.Left) return;
        if(mode==Mode.Cloud) {
            view.Yaw=startYaw+(e.X-origin.X)*0.01;
            view.Pitch=startPitch+(e.Y-origin.Y)*0.01;
            StorePose();
        } else if(mode==Mode.Scanner && !frozen) {
            var rect=Rectangle.Intersect(Rectangle.FromLTRB(Math.Min(origin.X,e.X),Math.Min(origin.Y,e.Y),
                Math.Max(origin.X,e.X)+1,Math.Max(origin.Y,e.Y)+1),new Rectangle(0,0,640,480));
            if(rect.Width>=8 && rect.Height>=8) view.Region=rect;
        }
    }

    void UpdateControls()
    {
        for(int i=0;i<tabs.Length;i++) {
            bool selected=(int)mode==i;
            tabs[i].BackColor=selected?Mint:PanelColor;
            tabs[i].ForeColor=selected?Ink:Color.White;
            choices[i].Checked=selected;
        }
        headline.Text=Names[(int)mode];
        hint.Text=frozen?"Captura fija. OBJ y PLY guardan la superficie visible. STL crea un relieve con base plana.":Tips[(int)mode];
        bool scanner=mode==Mode.Scanner;
        info.Width=scanner?264:640;
        capture.Visible=save.Visible=range.Visible=cutoff.Visible=scanner;
        capture.Enabled=active;
        capture.Text=frozen?"En vivo":"Capturar";
        cutoff.Enabled=!frozen;
        save.Enabled=frozen;
        pause.Text=power.Text=active?"Apagar sensor":"Encender sensor";
        output.Text=!active?"Sensor apagado":camera==null?"Solo vista local":"●  OBS Virtual Camera";
        tray.Text="Kinect Studio 3D · "+(active?Names[(int)mode]:"Apagada");
        screen.Cursor=mode==Mode.Cloud?Cursors.Hand:mode==Mode.Measure || scanner?Cursors.Cross:Cursors.Default;
    }
}
