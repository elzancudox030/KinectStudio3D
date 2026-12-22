using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;

// Every persisted value has a default and bounds, shared by the UI and the importer.
[AttributeUsage(AttributeTargets.Field)]
sealed class Dial : Attribute
{
    internal readonly string Group,Title;
    internal readonly int Min,Max,Default;
    internal readonly string[] Items;
    public Dial(string group,string title,int min,int max,int initial,params string[] items) {
        Group=group; Title=title; Min=min; Max=max; Default=initial; Items=items;
    }
}

sealed class Look
{
    // Fields receive their defaults through the descriptor table in the constructor.
#pragma warning disable 0649
    [Dial("Luz","Exposición digital · 1/10 EV",-30,30,0)] public int Exposure;
    [Dial("Luz","Brillo",-100,100,0)] public int Brightness;
    [Dial("Luz","Contraste",0,250,100)] public int Contrast;
    [Dial("Luz","Gamma · %",25,300,100)] public int Gamma;
    [Dial("Luz","Sombras",-100,100,0)] public int Shadows;
    [Dial("Luz","Altas luces",-100,100,0)] public int Highlights;
    [Dial("Color","Saturación",0,250,100)] public int Saturation;
    [Dial("Color","Tono · grados",-180,180,0)] public int Hue;
    [Dial("Color","Temperatura",-100,100,0)] public int Warmth;
    [Dial("Color","Matiz verde / magenta",-100,100,0)] public int Tint;
    [Dial("Color","Rojo · %",0,200,100)] public int Red;
    [Dial("Color","Verde · %",0,200,100)] public int Green;
    [Dial("Color","Azul · %",0,200,100)] public int Blue;
    [Dial("Detalle","Nitidez",0,200,0)] public int Sharpen;
    [Dial("Detalle","Suavizado espacial",0,100,0)] public int Soften;
    [Dial("Detalle","Reducción de ruido temporal",0,85,0)] public int Temporal;
    [Dial("Detalle","Viñeta",0,100,0)] public int Vignette;
    [Dial("Detalle","Niveles por canal",2,256,256)] public int Levels;
    [Dial("Detalle","Negativo",0,1,0)] public int Invert;
    [Dial("Encuadre","Espejo horizontal",0,1,0)] public int Mirror;
    [Dial("Encuadre","Voltear verticalmente",0,1,0)] public int Flip;
    [Dial("Encuadre","Zoom digital · %",100,400,100)] public int Scale;
    [Dial("Encuadre","Desplazar X con zoom",-100,100,0)] public int PanX;
    [Dial("Encuadre","Desplazar Y con zoom",-100,100,0)] public int PanY;

    [Dial("Captura RGB","Entrada · salida 640 × 480",0,1,0,"640 × 480 · 30 fps","1280 × 960 · 12 fps")] public int HD;
    [Dial("Captura RGB","Luz automática digital · %",0,100,0)] public int AutoLight;
    [Dial("Captura RGB","Gris objetivo · 0 a 255",40,200,114)] public int Target;
    [Dial("Captura RGB","Balance de blancos digital · %",0,100,0)] public int AutoWhite;
    [Dial("Fondo RGB","Recortar por profundidad",0,1,0)] public int Mask;
    [Dial("Fondo RGB","Reemplazo",0,1,0,"Color plano","Desenfoque")] public int Blur;
    [Dial("Fondo RGB","Radio de desenfoque",2,42,16)] public int BlurRadius;
    [Dial("Fondo RGB","Desde · mm",800,3950,800)] public int MaskNear;
    [Dial("Fondo RGB","Hasta · mm",850,4000,2200)] public int MaskFar;
    [Dial("Fondo RGB","Color de fondo",0,0xffffff,0x00b551)] public int Key;
    [Dial("Fondo RGB","Borde gradual · mm",0,350,0)] public int Feather;

    [Dial("Infrarrojo","Rango automático",0,1,1)] public int AutoIR;
    [Dial("Infrarrojo","Negro manual · 16 bits",0,65534,0)] public int BlackIR;
    [Dial("Infrarrojo","Blanco manual · 16 bits",1,65535,65535)] public int WhiteIR;
    [Dial("Infrarrojo","Paleta IR",0,5,0,"Gris","Visión verde","Ámbar","Hielo","Fuego","Personalizada")] public int IRPalette;
    [Dial("Infrarrojo","Color oscuro personalizado",0,0xffffff,0x060809)] public int IRLow;
    [Dial("Infrarrojo","Color claro personalizado",0,0xffffff,0x91ffae)] public int IRHigh;

    [Dial("Profundidad","Desde · mm",800,3950,800)] public int Near;
    [Dial("Profundidad","Hasta · mm",850,4000,4000)] public int Far;
    [Dial("Profundidad","Paleta",0,6,0,"Océano","Fuego","Glaciar","Gris","Arcoíris","Personalizada","Color único")] public int Palette;
    [Dial("Profundidad","Invertir paleta",0,1,0)] public int Reverse;
    [Dial("Profundidad","Color sin lectura",0,0xffffff,0x0b111d)] public int Background;
    [Dial("Profundidad","Cerca · personalizada",0,0xffffff,0xffb02a)] public int CloseColor;
    [Dial("Profundidad","Lejos · personalizada",0,0xffffff,0x126feb)] public int FarColor;

    [Dial("Esqueleto","Seguimiento sentado",0,1,0)] public int Seated;
    [Dial("Esqueleto","Mostrar mapa de fondo",0,1,1)] public int ShowDepth;
    [Dial("Esqueleto","Líneas",0,0xffffff,0xffffff)] public int Bone;
    [Dial("Esqueleto","Articulaciones",0,0xffffff,0xff4500)] public int Joint;
    [Dial("Esqueleto","Posiciones estimadas",0,0xffffff,0xffdb74)] public int Estimated;
    [Dial("Esqueleto","Grosor de línea",1,14,4)] public int Width;
    [Dial("Esqueleto","Radio de articulación",0,18,5)] public int Radius;

    [Dial("Nube 3D","Tamaño de punto · px",1,6,2)] public int Dot;
    [Dial("Nube 3D","Paso de muestreo · px",1,8,2)] public int Density;
    [Dial("Nube 3D","Giro horizontal · grados",-180,180,0)] public int Yaw;
    [Dial("Nube 3D","Giro vertical · grados",-180,180,0)] public int Pitch;
    [Dial("Nube 3D","Ampliación · %",20,700,100)] public int Zoom;
    [Dial("Exportación","Paso de muestreo · px",1,8,2)] public int Step;
    [Dial("Exportación","Salto máximo de malla · mm",1,250,45)] public int Jump;
    [Dial("Exportación","Base STL · mm",1,30,3)] public int Base;
    [Dial("Exportación","Altura del relieve · %",1,300,100)] public int Relief;
    [Dial("Medición","Unidad",0,3,1,"Milímetros","Centímetros","Metros","Pulgadas")] public int Unit;
    [Dial("Medición","Color del indicador",0,0xffffff,0xffffff)] public int Marker;
    [Dial("Medición","Grosor de la línea",1,10,2)] public int Line;
    [Dial("Medición","Mostrar distancia en vídeo",0,1,1)] public int ShowValue;

#pragma warning restore 0649
    internal static readonly Dictionary<string,Dial> Specs=new Dictionary<string,Dial>();
    internal static readonly FieldInfo[] Fields=typeof(Look).GetFields(BindingFlags.Instance|BindingFlags.Public);
    static Look() {
        foreach(var f in Fields) Specs.Add(f.Name,(Dial)Attribute.GetCustomAttribute(f,typeof(Dial)));
    }
    internal Look() { foreach(var f in Fields) f.SetValue(this,Specs[f.Name].Default); }
    internal Look Copy() { return (Look)MemberwiseClone(); }
    internal void Normalize(string changed) {
        if(HD==1 && Mask==1) { if(changed=="HD") Mask=0; else HD=0; }
        if (Near>=Far) { if(changed=="Near") Far=Near+1; else Near=Far-1; }
        if (MaskNear>=MaskFar) { if(changed=="MaskNear") MaskFar=MaskNear+1; else MaskNear=MaskFar-1; }
        if (BlackIR>=WhiteIR) { if(changed=="BlackIR") WhiteIR=BlackIR+1; else BlackIR=WhiteIR-1; }
    }
    internal static string[] Groups(Mode mode) {
        var groups=new List<string>();
        if(mode==Mode.Infrared) groups.Add("Infrarrojo");
        if(mode==Mode.Scanner) groups.Add("Exportación");
        if(mode==Mode.Measure) groups.Add("Medición");
        if(mode==Mode.Skeleton) groups.Add("Esqueleto");
        if(mode==Mode.Cloud) groups.Add("Nube 3D");
        if(mode>=Mode.Depth) groups.Add("Profundidad");
        groups.Add("Color"); groups.Add("Luz"); groups.Add("Detalle");
        if(mode==Mode.RGB || mode==Mode.Infrared) groups.Add("Encuadre");
        if(mode==Mode.RGB) { groups.Add("Captura RGB");groups.Add("Fondo RGB"); }
        return groups.ToArray();
    }

    internal void Save(string file,Mode mode) {
        string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var writer=new StreamWriter(tmp)) {
                writer.WriteLine("KinectStudio3D/1/"+mode);
                foreach(var f in Fields) writer.WriteLine(f.Name+"="+((int)f.GetValue(this)).ToString(CultureInfo.InvariantCulture));
            }
            if(File.Exists(file)) File.Replace(tmp,file,null);
            else File.Move(tmp,file);
        } finally { if(File.Exists(tmp)) File.Delete(tmp); }
    }
    internal static Look Load(string file,Mode mode) {
        if(new FileInfo(file).Length>32768) throw new InvalidDataException("Perfil demasiado grande.");
        var entries=File.ReadAllLines(file);
        if(entries.Length<2 || entries[0]!="KinectStudio3D/1/"+mode)
            throw new InvalidDataException("El perfil no corresponde al modo elegido.");
        var value=new Look();
        for(int i=1;i<entries.Length;i++) {
            string[] pair=entries[i].Split('=');
            Dial d; int v;
            if(pair.Length!=2 || !Specs.TryGetValue(pair[0],out d) ||
                !int.TryParse(pair[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out v) || v<d.Min || v>d.Max)
                throw new InvalidDataException("Ajuste no válido en la línea "+(i+1));
            typeof(Look).GetField(pair[0]).SetValue(value,v);
        }
        value.Normalize("");
        return value;
    }
    internal static Color Paint(int value) {return Color.FromArgb(value | unchecked((int)0xff000000));}
}
