# Prototipo web de HearMe: viabilidad y alcance

## Conclusión
HearMe **sí puede ofrecerse como prototipo web navegable** sin reconstruirlo, porque el proyecto Unity ya compila a
**WebGL** (Unity 6, WebAssembly). La versión web usa las mismas escenas, el mismo auditorio 3D, los mismos personajes
y la misma interfaz que la aplicación de Windows. No es una maqueta aparte.

No todo se puede trasladar al navegador. Por eso la versión web es un **prototipo demostrativo** y la aplicación de
Windows sigue siendo la versión completa.

## Qué funciona en el navegador
| Funcionalidad | En la web | Motivo |
|---|---|---|
| Menú, configuración (tema, modalidad, dificultad, duración), preparación | Sí | Igual que en Windows |
| Auditorio 3D con 41 personas animadas e iluminación | Sí | WebGL 2 |
| Cámara del orador y vista general, mirar con el mouse | Sí | |
| Temporizador, pausar/continuar, avisos, finalizar con aplauso | Sí | |
| Resultados del temporizador | Sí | Datos reales de la sesión |
| Historial | Sí, en el navegador | Se guarda en el almacenamiento del navegador (IndexedDB), no en el equipo |
| Análisis, preguntas e historial **de ejemplo** | Sí, rotulado «DEMOSTRACIÓN» | Botón «Ver un ejemplo (demostración, sin IA)». No lo genera Gemini |
| Grabación de voz | **No disponible** | La clase `Microphone` de Unity no funciona en WebGL; la app lo indica |
| Transcripción, análisis y preguntas con Gemini | **No disponible** | El servidor de IA corre en el equipo del estudiante (`localhost:3000`) y guarda la clave en `backend/.env`. Publicarlo exigiría un servidor en internet con la clave, fuera del alcance del prototipo |
| Guion en Word | **No disponible** | Requiere el análisis con Gemini |
| Botón «Salir» | Oculto | Los navegadores no permiten que una página se cierre sola |

## Limitaciones técnicas
- **Memoria:** el auditorio con 41 personajes animados usa unos 3 GB de memoria WebAssembly. Funciona en computadores
  con Chrome, Edge o Firefox actualizados. En celulares y tabletas puede no cargar o cerrarse por falta de memoria.
- **Primera carga:** unos 38 MB comprimidos. Después queda en la caché del navegador.
- Se requiere **WebGL 2**. Si el navegador no lo admite, la página lo dice.

## Cómo se publica
1. En Unity: menú **HearMe → Compilar versión web (iPhone y navegador)** (o `HearMeBuildTool.BuildWebBatch` en modo batch) genera `BuildWeb/`.
2. La página `index.html` propia (estilo HearMe y aviso de alcance) carga `Build/BuildWeb.*`.
3. Se publica como sitio estático en **GitHub Pages** (rama `gh-pages`). Los archivos `.unityweb` usan gzip con
   descompresión en el navegador, así que no requieren cabeceras especiales del servidor.

## Alternativa para la versión completa
Para usar voz e IA, se usa la aplicación de Windows con el backend local (ver `Manual_Instalacion.md`). Una versión web
completa necesitaría:
1. Desplegar el backend en un servicio con la clave como variable secreta (por ejemplo Render o Cloud Run).
2. Agregar control de uso para no agotar la cuota.
3. Reemplazar la captura de micrófono por la API `MediaRecorder` del navegador mediante un plugin JavaScript.
