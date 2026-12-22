using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

partial class Studio
{
    const string QueueName="OBSVirtualCamVideo";
    readonly Sensor sensor=new Sensor();
    readonly Viewer view=new Viewer();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer {Interval=12};
    readonly EventWaitHandle wake;
    readonly string channel;
    VirtualCamera camera;
    Mode mode;
    bool exiting,active,frozen,notified,ready;
    long lastFrame,lastStats,lastSent,retry;
    int frames;

    internal Studio(EventWaitHandle restoreEvent,string queue,string profileFolder=null)
    {
        wake=restoreEvent;
        channel=queue;
        InitializeLooks(profileFolder);
        LayoutWindow();
        SetupInspector();
        Shown+=delegate { SelectMode(Mode.RGB); timer.Start(); };
        timer.Tick+=delegate { TickFrame(); };
        FormClosed+=delegate {
            SaveChanges();
            writeDelay.Dispose();
            tips.Dispose();
            timer.Stop();
            tray.Visible=false;
            tray.Dispose();
            menu.Dispose();
            StopSensor();
            view.Dispose();
            timer.Dispose();
        };
    }

    void Restore()
    {
        if(exiting) return;
        Show();
        WindowState=FormWindowState.Normal;
        Activate();
        screen.Invalidate();
    }
    void MinimizeToTray()
    {
        Hide();
        if(notified) return;
        notified=true;
        tray.ShowBalloonTip(3500,Text,active?"La cámara sigue activa. Clic derecho en el icono para apagarla.":
            "Haz clic en el icono para volver.",ToolTipIcon.Info);
    }
    void ExitStudio() { exiting=true; Close(); }

    void SelectMode(Mode next,bool refreshGroups=true)
    {
        SaveChanges();
        dirty=false;
        mode=next;
        dragging=frozen=ready=false;
        screen.Image=null;
        Configure();
        view.Info="";
        info.Text="";
        fps.Text="Conectando…";
        try {
            sensor.Start(mode);
            active=true;
            TryConnect();
            lastStats=lastFrame=clock.ElapsedMilliseconds;
            frames=0;
            UpdateControls();
        } catch(Exception e) { Error(e.Message); }
        if(refreshGroups) SetGroups();
    }
    void TryConnect()
    {
        if(camera!=null) return;
        retry=clock.ElapsedMilliseconds+1800;
        try {camera=new VirtualCamera(channel);}
        catch(IOException) { return; }
        catch(UnauthorizedAccessException) { return; }
    }

    void StopSensor()
    {
        active=frozen=ready=false;
        screen.Image=null;
        if(camera!=null) {camera.Dispose();camera=null;}
        try {sensor.Dispose();} catch(InvalidOperationException) {}
        Array.Clear(view.Pixels,0,view.Pixels.Length);
        info.Text=fps.Text="";
    }
    void Toggle()
    {
        if(!active) { SelectMode(mode); return; }
        StopSensor();
        UpdateControls();
    }
    void Error(string reason)
    {
        StopSensor();
        UpdateControls();
        hint.Text=reason+"  Pulsa Encender sensor para reintentar.";
        if(!Visible) tray.ShowBalloonTip(4000,Text,hint.Text,ToolTipIcon.Warning);
    }
    void TickFrame()
    {
        if(wake!=null && wake.WaitOne(0)) Restore();
        if(!active) return;
        long now=clock.ElapsedMilliseconds;
        try {
            if(camera==null && now>=retry) {
                TryConnect();
                if(camera!=null) UpdateControls();
            }
            if(!frozen) {
                if(!sensor.Read(mode,view.Pixels,2)) {
                    if(now-lastFrame>6500) Error("Sin señal. Comprueba el cable y la alimentación.");
                    return;
                }
                lastFrame=now;
                view.Draw(sensor,mode);
                ready=true;
                frames++;
                if(screen.Image==null) screen.Image=view.Image;
                if(Visible) screen.Invalidate();
            } else if(now-lastSent<32) return;
            if(camera!=null) camera.Send(view.Pixels,now*1000000L);
            lastSent=now;
            if(now-lastStats>=600) {
                fps.Text=frozen?"CAPTURA FIJA":String.Format("640 × 480    ·    {0:F0} fps",frames*1000.0/(now-lastStats));
                info.Text=view.Info;
                if(camera==null) hint.Text="Salida ocupada. Detén la cámara virtual en OBS para conectar automáticamente.";
                frames=0;
                lastStats=now;
            }
        } catch(Exception ex) { Error(ex.Message); }
    }
    void CaptureScan()
    {
        if(!ready || mode!=Mode.Scanner || !active) return;
        if(!frozen && sensor.Valid==0) {hint.Text="Sin profundidad válida. Aleja el objeto de la cámara.";return;}
        frozen=!frozen;
        dragging=false;
        lastFrame=clock.ElapsedMilliseconds;
        if(frozen) {
            view.Draw(sensor,mode);
            screen.Invalidate();
        }
        UpdateControls();
    }
    void Export()
    {
        if(!frozen || mode!=Mode.Scanner) return;
        using(var dialog=new SaveFileDialog {
            Title="Exportar captura 3D",
            FileName="Kinect-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),
            Filter="Superficie OBJ|*.obj|Malla y puntos PLY|*.ply|Relieve con base STL|*.stl",
            OverwritePrompt=true,AddExtension=true
        }) {
            if(dialog.ShowDialog(this)!=DialogResult.OK || !frozen || mode!=Mode.Scanner) return;
            try {
                UseWaitCursor=true;
                var scan=new Scan(sensor.XYZ,view.Region,view.Limit,Current.Step,Current.Near,
                    Current.Jump,Current.Base,Current.Relief);
                scan.Save(dialog.FileName);
                hint.Text=String.Format("Guardado · {0:N0} puntos de origen · {1}",scan.Points.Count,Path.GetFileName(dialog.FileName));
            } catch(Exception ex) { MessageBox.Show(this,ex.Message,"No se pudo exportar"); }
            finally {UseWaitCursor=false;}
        }
    }

    [STAThread] static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool firstInstance;
        using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\KinectStudio3D.Open",out firstInstance)) {
            if(!firstInstance) {show.Set();return;}
            using(var studio=new Studio(show,QueueName)) Application.Run(studio);
        }
    }
}
