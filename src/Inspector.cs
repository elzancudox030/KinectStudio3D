using System;
using System.Drawing;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Windows.Forms;

partial class Studio
{
    readonly Look[] settings=new Look[7];
    readonly Panel tools=new Panel(), dials=new Panel();
    readonly ComboBox section=new ComboBox(), preset=new ComboBox();
    readonly List<Action> readers=new List<Action>();
    readonly ToolTip tips=new ToolTip();
    readonly System.Windows.Forms.Timer writeDelay=new System.Windows.Forms.Timer { Interval=600 };
    Look Current {get {return settings[(int)mode];}}
    bool syncing,dirty;
    Button expand;
    long lastMove=-10000;
    Label motorStatus;
    NumericUpDown tilt;
    string directory;
    readonly string[] lastGroup=new string[7];

    void InitializeLooks(string profileFolder=null)
    {
        directory=profileFolder;
        if(channel==QueueName) directory=Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),"KinectStudio3D");
        for(int i=0;i<settings.Length;i++) {
            string file=directory==null?null:Path.Combine(directory,((Mode)i)+".k3d");
            try {settings[i]=File.Exists(file)?Look.Load(file,(Mode)i):new Look();}
            catch(Exception) {settings[i]=new Look();}
        }
        writeDelay.Tick+=delegate {SaveChanges();};
    }
    void SaveChanges()
    {
        writeDelay.Stop();
        if(!dirty || directory==null) return;
        try {
            Directory.CreateDirectory(directory);
            Current.Save(Path.Combine(directory,mode+".k3d"),mode);
            dirty=false;
        } catch(Exception e) {hint.Text="No se pudieron guardar los ajustes. "+e.Message;}
    }
    void MarkChanged() {dirty=true;writeDelay.Stop();writeDelay.Start();}
    void Configure()
    {
        view.Configure(Current);
        sensor.Options=Current;
        if(mode==Mode.Scanner && (int)cutoff.Value!=Current.Far) cutoff.Value=Current.Far;
        if(active && frozen) {
            view.Draw(sensor,mode);
            screen.Invalidate();
        }
    }
    void Changed(string field)
    {
        if(syncing) return;
        Current.Normalize(field);
        MarkChanged();
        bool restart=active && mode==Mode.RGB && ((sensor.Mask!=null)!=(Current.Mask==1) || sensor.HD!=(Current.HD==1));
        if(restart) {
            SelectMode(mode,false);
            SyncDials();
            if(active && Current.Mask==1) hint.Text="El recorte utiliza 640 × 480. Si eliges la entrada de 1280 × 960, el recorte se desactiva.";
            else if(active && Current.HD==1) hint.Text="Entrada 1280 × 960 sin recorte de fondo. El zoom se aplica antes de reducir la imagen.";
            return;
        }
        if(active && mode==Mode.Skeleton) {
            try {
                var track=Current.Seated==1?Microsoft.Kinect.SkeletonTrackingMode.Seated:Microsoft.Kinect.SkeletonTrackingMode.Default;
                if(sensor.Device.SkeletonStream.TrackingMode!=track) sensor.Device.SkeletonStream.TrackingMode=track;
            } catch(Exception e) {Current.Seated=0;hint.Text=e.Message;}
        }
        Configure();
        SyncDials();
    }
    void SyncDials()
    {
        syncing=true;
        try {foreach(var read in readers) read();}
        finally {syncing=false;}
    }
    void StorePose()
    {
        Current.Yaw=Math.Max(-180,Math.Min(180,(int)Math.Round(Math.IEEERemainder(view.Yaw*180/Math.PI,360))));
        Current.Pitch=Math.Max(-180,Math.Min(180,(int)Math.Round(Math.IEEERemainder(view.Pitch*180/Math.PI,360))));
        Current.Zoom=(int)Math.Round(view.Zoom*100);
        MarkChanged();SyncDials();
    }

    void Place(Control parent,Control c,int x,int y,int w,int h) {
        c.SetBounds(x,y,w,h);
        parent.Controls.Add(c);
    }
    void StyleList(ComboBox list)
    {
        list.DropDownStyle=ComboBoxStyle.DropDownList;
        list.FlatStyle=FlatStyle.Flat;
        list.BackColor=PanelColor; list.ForeColor=Color.White;
        list.IntegralHeight=false; list.DropDownHeight=250;
    }
    Label ToolLabel(string title,int y) {
        var label=new Label{Text=title,ForeColor=Muted,TextAlign=ContentAlignment.MiddleLeft};
        Place(dials,label,2,y,293,23);
        return label;
    }
    void SetupInspector()
    {
        fps.SetBounds(515,12,238,40);
        headline.Width=267;
        expand=ActionButton("Ajustes  ›",764,15,124,34,delegate {ShowInspector(!tools.Visible);});
        expand.ForeColor=Mint;
        tools.BackColor=Color.FromArgb(20,30,45);
        Place(this,tools,910,0,350,644);
        var head=Caption("Ajustes",18,11,132,36,21,Color.White,true);
        tools.Controls.Add(head);
        var reset=ActionButton("Restaurar grupo",174,12,158,34,ResetGroup);
        tools.Controls.Add(reset);
        StyleList(section);
        Place(tools,section,18,60,314,28);
        section.SelectedIndexChanged+=delegate {
            if(syncing || section.SelectedIndex<0) return;
            lastGroup[(int)mode]=section.Text;
            BuildDials();
        };
        Place(tools,dials,18,98,316,388);
        dials.AutoScroll=true;
        var line=Caption("ESTILOS Y PERFILES",18,488,310,22,11,Mint,true);
        tools.Controls.Add(line);
        StyleList(preset);
        preset.Items.AddRange(new object[]{"Natural","Más luz","Cálido","Frío","Cine","Blanco y negro","Colores vivos","Noche verde","Retro"});
        preset.SelectedIndex=0;
        Place(tools,preset,18,516,206,29);
        tools.Controls.Add(ActionButton("Aplicar",232,512,100,33,ApplyPreset));
        tools.Controls.Add(ActionButton("Abrir perfil",18,553,152,34,delegate{Profile(false);}));
        tools.Controls.Add(ActionButton("Guardar perfil",178,553,154,34,delegate{Profile(true);}));
        tools.Controls.Add(ActionButton("Restaurar todo el modo",18,595,314,34,delegate {
            settings[(int)mode]=new Look();preset.SelectedIndex=0;Changed("");
        }));
        ShowInspector(Screen.FromControl(this).WorkingArea.Width>=1280);
    }
    void ShowInspector(bool open)
    {
        tools.Visible=open;
        ClientSize=new Size(open?1260:910,644);
        expand.Text=open?"Ocultar  ‹":"Ajustes  ›";
        if(Visible && open) {
            Rectangle area=Screen.FromControl(this).WorkingArea;
            Left=Math.Max(area.Left,Math.Min(Left,area.Right-Width));
        }
    }
    void SetGroups()
    {
        syncing=true;
        section.Items.Clear();
        section.Items.AddRange(Look.Groups(mode));
        section.Items.Add("Motor de inclinación");
        section.SelectedIndex=Math.Max(0,section.Items.IndexOf(lastGroup[(int)mode]??""));
        preset.SelectedIndex=0;
        syncing=false;
        BuildDials();
    }
    void BuildDials()
    {
        readers.Clear();
        dials.SuspendLayout();
        dials.AutoScrollPosition=Point.Empty;
        while(dials.Controls.Count!=0) dials.Controls[0].Dispose();
        int y=0;
        if(section.Text=="Motor de inclinación") MotorPanel();
        else foreach(var f in Look.Fields) {
            Dial spec=Look.Specs[f.Name];
            if(spec.Group==section.Text) y+=AddDial(f,spec,y);
        }
        dials.ResumeLayout(true);
        SyncDials();
    }
    int AddDial(FieldInfo f,Dial spec,int y)
    {
        Func<int> value=delegate {return (int)f.GetValue(Current);};
        Action<int> update=delegate(int n) {
            if(syncing || value()==n) return;
            f.SetValue(Current,n);
            Changed(f.Name);
        };
        Func<bool> enabled=delegate {
            return !((f.Name=="BlackIR" || f.Name=="WhiteIR") && Current.AutoIR==1)
                && !((f.Name=="PanX" || f.Name=="PanY") && Current.Scale==100);
        };
        if(spec.Max==1 && spec.Items.Length==0) {
            var check=new CheckBox {Text=spec.Title,ForeColor=Color.White,Cursor=Cursors.Hand};
            Place(dials,check,2,y+2,300,34);
            check.CheckedChanged+=delegate {update(check.Checked?1:0);};
            readers.Add(delegate {check.Checked=value()!=0;});
            return 42;
        }
        var title=ToolLabel(spec.Title,y);
        tips.SetToolTip(title,"Doble clic para restablecer este valor");
        title.DoubleClick+=delegate {update(spec.Default);};
        if(spec.Items.Length>0) {
            var list=new ComboBox();
            StyleList(list);
            list.Items.AddRange(spec.Items);
            Place(dials,list,2,y+23,292,26);
            list.SelectedIndexChanged+=delegate {if(list.SelectedIndex>=0) update(list.SelectedIndex);};
            readers.Add(delegate {list.SelectedIndex=value();});
            return 58;
        }
        if(spec.Max==0xffffff) {
            var b=new Button {FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;
            Place(dials,b,2,y+23,292,26);
            b.Click+=delegate {
                using(var picker=new ColorDialog {Color=Look.Paint(value()),FullOpen=true})
                    if(picker.ShowDialog(this)==DialogResult.OK && !b.IsDisposed) update(picker.Color.ToArgb()&0xffffff);
            };
            readers.Add(delegate {
                b.BackColor=Look.Paint(value());
                b.ForeColor=b.BackColor.GetBrightness()<0.5?Color.White:Color.Black;
                b.Text="#"+value().ToString("X6");
            });
            return 56;
        }
        var slide=new TrackBar {Minimum=spec.Min,Maximum=spec.Max,TickStyle=TickStyle.None,AutoSize=false,
            SmallChange=1, LargeChange=Math.Max(1,(spec.Max-spec.Min)/20),Cursor=Cursors.Hand};
        var num=new NumericUpDown {Minimum=spec.Min,Maximum=spec.Max,BackColor=PanelColor,ForeColor=Color.White,
            TextAlign=HorizontalAlignment.Right,BorderStyle=BorderStyle.FixedSingle};
        title.Width=229;
        Place(dials,num,236,y+1,76,25);
        Place(dials,slide,0,y+24,314,29);
        slide.ValueChanged+=delegate {update(slide.Value);};
        num.ValueChanged+=delegate {update((int)num.Value);};
        readers.Add(delegate {
            int n=value();
            if(slide.Value!=n) slide.Value=n;
            if(num.Value!=n) num.Value=n;
            slide.Enabled=num.Enabled=enabled();
        });
        return 55;
    }

    void MotorPanel()
    {
        ToolLabel("Inclinación vertical · grados",0);
        tilt=new NumericUpDown {Minimum=-27,Maximum=27,BackColor=PanelColor,ForeColor=Color.White};
        Place(dials,tilt,2,34,94,30);
        dials.Controls.Add(ActionButton("Mover motor",108,28,186,36,MoveMotor));
        var help=ToolLabel("Elige entre −27° y +27°. Para centrar, usa 0°. Deja espacio libre y mantén la base estable. La posición no se guarda en perfiles.",85);
        help.Height=96;
        motorStatus=ToolLabel("",192);
        motorStatus.Height=105;
        motorStatus.ForeColor=Mint;
        if(active) try {
            int angle=sensor.Device.ElevationAngle;
            if(angle>=-27 && angle<=27) {tilt.Value=angle;motorStatus.Text="Lectura actual · "+angle+"°";}
            else motorStatus.Text="Lectura de ángulo fuera de rango.";
        } catch(Exception e) {motorStatus.Text=e.Message;}
    }
    void MoveMotor()
    {
        if(!active) {motorStatus.Text="Enciende el sensor primero.";return;}
        if(clock.ElapsedMilliseconds-lastMove<5000) {motorStatus.Text="Espera 5 segundos entre movimientos.";return;}
        lastMove=clock.ElapsedMilliseconds;
        try {sensor.Device.ElevationAngle=(int)tilt.Value;motorStatus.Text="Ángulo solicitado · "+tilt.Value+"°";}
        catch(Exception e) {motorStatus.Text="El sensor rechazó el movimiento. "+e.Message;}
    }
    void ResetGroup()
    {
        if(section.Text=="Motor de inclinación") {tilt.Value=0;return;}
        foreach(var f in Look.Fields) {
            Dial spec=Look.Specs[f.Name];
            if(spec.Group==section.Text) f.SetValue(Current,spec.Default);
        }
        Changed("");
    }
    void ApplyPreset()
    {
        Look p=Current;
        foreach(var f in Look.Fields) {
            Dial spec=Look.Specs[f.Name];
            if(spec.Group=="Luz" || spec.Group=="Color" || spec.Group=="Detalle") f.SetValue(p,spec.Default);
        }
        switch(preset.SelectedIndex) {
            case 1: p.Exposure=5;p.Shadows=30;p.Temporal=25;break;
            case 2: p.Warmth=36;p.Saturation=110;p.Gamma=108;break;
            case 3: p.Warmth=-34;p.Contrast=108;p.Blue=105;break;
            case 4: p.Contrast=118;p.Shadows=12;p.Saturation=78;p.Vignette=42;p.Tint=-9;break;
            case 5: p.Saturation=0;p.Contrast=117;p.Sharpen=26;break;
            case 6: p.Saturation=155;p.Contrast=110;p.Sharpen=35;break;
            case 7: p.Gamma=150;p.Red=15;p.Green=135;p.Blue=30;p.Vignette=45;break;
            case 8: p.Levels=12;p.Shadows=25;p.Contrast=90;p.Warmth=24;p.Vignette=45;break;
        }
        Changed("");
    }
    void Profile(bool write)
    {
        using(FileDialog dlg=write?(FileDialog)new SaveFileDialog {FileName=mode+"-perfil"}:new OpenFileDialog()) {
            dlg.Filter="Perfil Kinect Studio 3D (*.k3d)|*.k3d";
            dlg.DefaultExt="k3d";
            dlg.AddExtension=true;
            dlg.RestoreDirectory=true;
            Mode original=mode;
            if(dlg.ShowDialog(this)!=DialogResult.OK || original!=mode) return;
            try {
                if(write) Current.Save(dlg.FileName,mode);
                else { settings[(int)mode]=Look.Load(dlg.FileName,mode);Changed(""); }
                hint.Text=(write?"Guardado · ":"Cargado · ")+Path.GetFileName(dlg.FileName);
            } catch(Exception ex) {MessageBox.Show(this,ex.Message,"Perfil");}
        }
    }
}
