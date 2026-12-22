# Kinect Studio 3D

Una aplicación de escritorio para reutilizar la Kinect de Xbox 360 como webcam, cámara infrarroja y sensor 3D en Windows. La misma ventana controla la vista previa local y el vídeo que reciben las aplicaciones conectadas a **OBS Virtual Camera**.

## Inicio rápido

1. Conecta la fuente externa de la Kinect. Instala [Kinect for Windows SDK 1.8](https://www.microsoft.com/en-us/download/details.aspx?id=40278) con el USB del sensor desconectado y vuelve a conectarlo al terminar. La Kinect de Xbox 360 necesita el SDK completo.
2. Para usarla como webcam, instala [OBS Studio para Windows](https://obsproject.com/). El visor local funciona sin abrir OBS. [Ayuda con el registro de la cámara virtual](https://obsproject.com/kb/virtual-camera-troubleshooting).
3. Descarga el código del repositorio, descomprime el ZIP y ejecuta `build.cmd`. Necesitas Windows x64 y el compilador de .NET Framework 4.x. El script genera `bin\KinectStudio3D.exe`, copia el ensamblado del SDK instalado en tu equipo y ejecuta las pruebas sin cámara.
4. Abre `bin\KinectStudio3D.exe`. Comienza en RGB. En Discord, entra en **Ajustes de usuario → Voz y vídeo → Cámara** y selecciona **OBS Virtual Camera**. Si instalaste OBS con Discord abierto, reinicia Discord por completo.

Probado con Windows 10 x64, Kinect para Xbox 360, SDK 1.8 y OBS Studio 33.0.3. Microsoft no incluye Windows 10 entre los sistemas de su ficha del SDK. Otras versiones de OBS pueden cambiar el formato de memoria compartida.

## Modos disponibles

| Modo | Cómo usarlo |
| --- | --- |
| Cámara RGB | Vídeo en color a 640 × 480, hasta 30 fps. |
| Infrarrojo | Muestra luz infrarroja reflejada en escala de grises. No indica temperatura. |
| Profundidad | Del naranja al violeta, de cerca a lejos. Las zonas oscuras carecen de lectura. |
| Esqueleto | Entra de cuerpo entero en el plano. Las líneas finas indican articulaciones estimadas. |
| Nube de puntos | Arrastra para rotar, gira la rueda para acercar y haz doble clic para volver al ángulo inicial. |
| Escáner 3D | Arrastra para recortar, limita el fondo en milímetros y pulsa **Capturar → Exportar**. **En vivo** libera la captura. |
| Medición | El primer clic muestra la profundidad en el eje óptico. El segundo calcula la distancia euclídea entre dos puntos 3D. Clic derecho para reiniciar. |

El sensor cambia de flujo al alternar entre RGB, infrarrojos y profundidad. Es normal que la imagen tarde un instante en volver. Las lecturas son aproximadas. Evita el sol directo, cristales y superficies muy reflectantes. Prueba primero a una distancia de 1 a 2 m.

## Escaneado para impresión

Apoya la Kinect, mantén el objeto quieto y ajusta **Fondo (mm)** para excluir la pared. Arrastra un rectángulo alrededor del objeto. Revisa que no quede recortado. Un doble clic elimina el recorte.

- **OBJ** guarda la superficie visible en milímetros. Los triángulos con saltos de profundidad mayores de 45 mm se omiten.
- **PLY** conserva también los puntos sin caras. Las coordenadas se obtienen de la calibración del sensor.
- **STL** crea un relieve sobre una cuadrícula rectangular con una base de 3 mm. Usa una separación lateral estimada, cierra los bordes y lleva las zonas sin lectura hasta la base. Revisa la escala y los huecos en tu laminador.

Es una captura de una sola vista, muestreada cada dos píxeles. La parte posterior del objeto queda fuera de la medición. Para una pieza de precisión o un modelo de 360° se necesita otro proceso.

## Segundo plano y privacidad

**La X y minimizar mantienen la cámara encendida.** Pulsa el icono de la Kinect junto al reloj o abre el ejecutable otra vez para restaurar la ventana. Clic derecho para cambiar de modo, apagar el sensor o salir. **Salir y apagar** libera el sensor y la salida virtual. No se añade al inicio de Windows.

El modo seleccionado, incluidos los marcadores de medida y el recorte, se envía a las aplicaciones que usen la cámara virtual. En una llamada con vídeo activo los demás podrán verlo. La aplicación no inicia llamadas, no captura audio ni guarda imágenes. Solo escribe modelos cuando eliges exportar. El procesamiento se realiza en tu equipo.

## Diagnóstico y pruebas

- **Solo vista local** significa que la salida está ocupada. Detén la cámara virtual de OBS u otro emisor. La app vuelve a intentarlo automáticamente.
- Si el sensor está ocupado, cierra otros visores de Kinect. Tras una desconexión, conecta la corriente y el USB y pulsa **Encender sensor**.
- Si la cámara no aparece en la lista, comprueba que el módulo de cámara virtual de OBS esté registrado. No pulses **Iniciar cámara virtual** en OBS mientras Kinect Studio 3D esté emitiendo.

Ejecuta estas pruebas desde la carpeta del proyecto. Cierra la aplicación antes de las pruebas físicas. Los modos de prueba utilizan una cola de vídeo aislada.

```bat
build.cmd
bin\Tests.exe --sensor
bin\Tests.exe --window
```

La compilación prueba la geometría, la orientación y el cierre de la malla STL, la medición y la salida NV12. La prueba de sensor requiere una escena con profundidad válida. La prueba de ventana comprueba el cierre a la bandeja, la continuidad de vídeo, la restauración y el apagado y reinicio del sensor.

## Licencia y dependencias

Código propio bajo [licencia MIT](LICENSE). El SDK de Microsoft y OBS Studio se instalan por separado y conservan sus licencias. El emisor implementa en C# el [protocolo de la cámara virtual de OBS para Windows](https://github.com/obsproject/obs-studio/blob/33.0.3/plugins/win-dshow/shared-memory-queue.c). Este proyecto es independiente de Microsoft y OBS.
