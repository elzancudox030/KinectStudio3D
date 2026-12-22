# Kinect Studio 3D

Una aplicación de escritorio para reutilizar la Kinect de Xbox 360 como webcam, cámara infrarroja y sensor 3D en Windows. La misma ventana controla la vista previa local y el vídeo que reciben las aplicaciones conectadas a **OBS Virtual Camera**.

## Inicio rápido

1. Conecta la fuente externa de la Kinect. Instala [Kinect for Windows SDK 1.8](https://www.microsoft.com/en-us/download/details.aspx?id=40278) con el USB del sensor desconectado y vuelve a conectarlo al terminar. La Kinect de Xbox 360 necesita el SDK completo.
2. Para usarla como webcam, instala [OBS Studio para Windows](https://obsproject.com/). El visor local funciona sin abrir OBS. [Ayuda con el registro de la cámara virtual](https://obsproject.com/kb/virtual-camera-troubleshooting).
3. Descarga el código del repositorio, descomprime el ZIP y ejecuta `build.cmd`. Necesitas Windows x64 y el compilador de .NET Framework 4.x. El script genera `bin\KinectStudio3D.exe`, copia el ensamblado del SDK instalado en tu equipo y ejecuta las pruebas sin cámara.
4. Abre `bin\KinectStudio3D.exe`. Comienza en RGB. En Discord, entra en **Ajustes de usuario → Voz y vídeo → Cámara** y selecciona **OBS Virtual Camera**. Si instalaste OBS con Discord abierto, reinicia Discord por completo.

Probado con Windows 10 x64, Kinect para Xbox 360, SDK 1.8 y OBS Studio 33.0.3. Microsoft no incluye Windows 10 entre los sistemas de su ficha del SDK. Otras versiones de OBS pueden cambiar el formato de memoria compartida.

## Ajustes en vivo

Elige un modo, abre **Ajustes** y selecciona un grupo en la lista superior. Mueve el deslizador o escribe el valor exacto. Haz doble clic en el título de un deslizador para recuperar su valor inicial. El panel muestra los ajustes aplicables al modo seleccionado.

| Grupo | Qué puedes cambiar |
| --- | --- |
| Color | Saturación, tono, temperatura, matiz y ganancia independiente de rojo, verde y azul. |
| Luz | Exposición digital, brillo, contraste, gamma, sombras y altas luces. |
| Detalle | Nitidez, suavizado, reducción de ruido temporal, viñeta, niveles por canal y negativo. |
| Encuadre | Espejo, volteo vertical, zoom de 1× a 4× y posición del recorte en RGB e infrarrojos. |
| Captura RGB | Entrada de 640 × 480 a 30 fps o 1280 × 960 a 12 fps, luz y balance de blancos automáticos por software. La entrada grande se recorta antes de reducirla. La salida sigue en 640 × 480. |
| Fondo RGB | Sustitución por color o desenfoque, distancia mínima y máxima, borde gradual y radio de desenfoque. Usar profundidad activa la entrada de 640 × 480. Volver a 1280 × 960 desactiva el recorte de fondo. |
| Infrarrojo | Rango automático o umbrales de negro y blanco sobre la señal de 16 bits. Seis paletas, incluida una con dos colores a elegir. |
| Profundidad | Límites en mm, siete paletas, inversión y colores para zonas cercanas, lejanas y sin lectura. |
| Esqueleto | Seguimiento sentado, mapa de fondo, colores de huesos y articulaciones, grosor y radio de puntos. |
| Nube 3D | Tamaño de punto, paso de muestreo, giro en dos ejes y ampliación. |
| Exportación | Paso de muestreo, salto máximo de la malla, grosor de base y altura del relieve STL. |
| Medición | mm, cm, metros o pulgadas, color y grosor del indicador, texto en la imagen. |
| Motor de inclinación | Elige de −27° a +27° y pulsa **Mover motor**. Deja la base estable y espacio libre. Espera al menos cinco segundos entre movimientos. Los perfiles nunca mueven el motor. |

### Perfiles y estilos

Cada modo recuerda su última configuración en `%LOCALAPPDATA%\KinectStudio3D`. **Guardar perfil** crea una copia portátil `.k3d` del modo actual. Para recuperarla, selecciona ese mismo modo y pulsa **Abrir perfil**. Un archivo de otro modo o con valores fuera de rango se rechaza. Los perfiles solo incluyen parámetros, sin imágenes ni posición del motor.

**Aplicar** carga un estilo de imagen. Prueba **Más luz**, **Cálido**, **Frío**, **Cine**, **Blanco y negro**, **Colores vivos**, **Noche verde** y **Retro**. **Natural** restablece Luz, Color y Detalle. **Restaurar grupo** afecta a la sección abierta y **Restaurar todo el modo** devuelve los parámetros de ese modo a sus valores iniciales.

Para Discord, empieza en RGB con entrada de 30 fps. Para ocultar una pared, activa **Fondo RGB**, elige el desenfoque y reduce la distancia máxima hasta separar la pared de tu silueta. El sensor puede perder bordes u objetos. Revisa la vista previa antes de compartirla. Los filtros, el desenfoque y el muestreo denso pueden reducir la frecuencia de imagen.

Los ajustes de exposición y balance de blancos se aplican a la imagen ya capturada. El modelo de Xbox 360 probado rechaza los ajustes manuales de cámara del SDK. Los colores y efectos no alteran las coordenadas 3D exportadas, pero los límites de profundidad sí recortan la geometría.

## Modos disponibles

| Modo | Cómo usarlo |
| --- | --- |
| Cámara RGB | Vídeo en color a 640 × 480, hasta 30 fps. |
| Infrarrojo | Muestra luz infrarroja reflejada en escala de grises. No indica temperatura. |
| Profundidad | La paleta inicial va del naranja al violeta, de cerca a lejos. |
| Esqueleto | Entra de cuerpo entero en el plano. Las líneas finas indican articulaciones estimadas. |
| Nube de puntos | Arrastra para rotar, gira la rueda para acercar y haz doble clic para volver al ángulo inicial. |
| Escáner 3D | Arrastra para recortar, limita el fondo en milímetros y pulsa **Capturar → Exportar**. **En vivo** libera la captura. |
| Medición | El primer clic muestra la profundidad en el eje óptico. El segundo calcula la distancia euclídea entre dos puntos 3D. Clic derecho para reiniciar. |

El sensor cambia de flujo al alternar entre RGB, infrarrojos y profundidad. Es normal que la imagen tarde un instante en volver. Las lecturas son aproximadas. Evita el sol directo, cristales y superficies muy reflectantes. Prueba primero a una distancia de 1 a 2 m.

## Escaneado para impresión

Apoya la Kinect, mantén el objeto quieto y ajusta **Fondo (mm)** para excluir la pared. Arrastra un rectángulo alrededor del objeto. Revisa que no quede recortado. Un doble clic elimina el recorte.

- **OBJ** guarda la superficie visible en milímetros. Se omiten los triángulos con saltos de profundidad superiores al límite elegido, inicialmente 45 mm.
- **PLY** conserva también los puntos sin caras. Las coordenadas se obtienen de la calibración del sensor.
- **STL** crea un relieve sobre una cuadrícula rectangular con una base ajustable de 3 mm por defecto. Usa una separación lateral estimada, cierra los bordes y lleva las zonas sin lectura hasta la base. Revisa la escala y los huecos en tu laminador.

Es una captura de una sola vista, muestreada cada dos píxeles por defecto. La parte posterior del objeto queda fuera de la medición. Para una pieza de precisión o un modelo de 360° se necesita otro proceso.

## Segundo plano y privacidad

**La X y minimizar mantienen la cámara encendida.** Pulsa el icono de la Kinect junto al reloj o abre el ejecutable otra vez para restaurar la ventana. Clic derecho para cambiar de modo, apagar el sensor o salir. **Salir y apagar** libera el sensor y la salida virtual. No se añade al inicio de Windows.

El modo seleccionado, incluidos los efectos, los marcadores de medida y el recorte, se envía a las aplicaciones que usen la cámara virtual. En una llamada con vídeo activo los demás podrán verlo. La aplicación no inicia llamadas, no captura audio ni guarda imágenes. Conserva los ajustes localmente y solo escribe modelos cuando eliges exportar. El procesamiento se realiza en tu equipo.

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
