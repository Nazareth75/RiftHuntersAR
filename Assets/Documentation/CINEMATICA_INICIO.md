# Cinemática antes del juego

El botón Jugar del menú abre ahora `CinematicaInicio`. Esta escena reproduce el video proporcionado y abre `ARGame` al terminar. El botón **SALTAR**, con fondo transparente, texto claro y borde cian, permite entrar al juego desde el inicio, incluso mientras se prepara el video.

- Video vertical completo, sin recorte ni estiramiento, con audio.
- Botón colocado arriba a la derecha y ajustado al área segura del teléfono.
- Protección ante toques repetidos: se solicita una sola carga del juego.
- Si falta el video, falla el reproductor o no se prepara en 15 segundos, se continúa al juego.
- Se libera la textura de video al salir de la escena.
- La cámara AR empieza cuando se abre la escena del juego.

Archivos principales:

- `Assets/Scenes/Cinematica/CinematicaInicio.unity`: escena con reproductor, pantalla, botón y sistema de eventos.
- `Assets/Scripts/UI/Visual/CinematicaInicio.cs`: preparación, reproducción, salto, finalización y liberación de recursos.
- `Assets/Scripts/UI/Visual/VisualMainMenu.cs`: Jugar abre la cinemática y evita cargas duplicadas.
- `Assets/Videos/CinematicaInicio.mp4`: video correcto de WhatsApp de las 14.39.31, de unos 10 segundos, H.264 / AAC, resolución 720×1280 y 24 FPS. Se copia exactamente, conservando su pista de audio original sin recodificar. El archivo original de Descargas no se modifica.
- `ProjectSettings/EditorBuildSettings.asset`: MainMenu → CinematicaInicio → ARGame, las tres habilitadas.

Para probar: abrir MainMenu, entrar en Play y pulsar Jugar. Comprobar una vez Saltar y otra vez dejar el video hasta el final. En Android hay que instalar una nueva APK para recibir estos cambios y comprobar reproducción, sonido y respuesta del botón en el teléfono.
