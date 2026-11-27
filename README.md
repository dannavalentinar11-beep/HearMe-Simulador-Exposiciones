# HearMe — Simulador interactivo de exposiciones para estudiantes universitarios

**Practica. Expón. Mejora.**
Proyecto académico de **Danna Rueda** (única integrante) · Ingeniería Multimedia · Formulación y Evaluación de Proyectos (F-13).

HearMe permite practicar exposiciones en un auditorio 3D frente a un público virtual: controlas el tiempo, grabas tu voz
(con consentimiento) y recibes retroalimentación con inteligencia artificial (Gemini) sobre claridad, organización,
muletillas, ritmo y respuestas a preguntas del público.

![Menú principal](Evidencias/Entrega/01_menu_principal.png)

## Prototipo web navegable
**https://dannavalentinar11-beep.github.io/HearMe-Simulador-Exposiciones/**

Es la misma aplicación Unity compilada a WebGL, con práctica completa en el navegador: configuración, auditorio 3D
con público animado y dos cámaras, temporizador, **grabación con el micrófono del navegador** (pide permiso),
**transcripción, análisis y preguntas del público con Gemini** a través del servidor de IA publicado en Render
(`https://hearme-ia.onrender.com`; la clave vive solo allí como variable secreta), guion descargable en Word e historial
guardado en el navegador. El servidor gratuito se apaga sin uso (la primera conexión tarda hasta 1 minuto) y tiene un
límite de uso por hora y por día para proteger la cuota. Se recomienda un computador con Chrome, Edge o Firefox.
Detalles: [docs/Prototipo_Web.md](docs/Prototipo_Web.md).

## Características
| Funcionalidad | Estado |
|---|---|
| Menú, configuración (tema, 4 modalidades, 3 dificultades, duración 1/3/5/10/15/20 min) y preparación | Implementado |
| Auditorio 3D: 160 butacas, 41 personas animadas, iluminación cinematográfica, 2 cámaras (orador y vista general) | Implementado |
| Temporizador con pausar/continuar, aviso a 30 s y aviso al llegar al objetivo (no corta la exposición) | Implementado |
| Micrófono con consentimiento, prueba de nivel, estado «Grabando», pausa y manejo de errores | Implementado (Windows) |
| Público atento o distraído según la dificultad; aplauso al finalizar | Implementado (comportamiento **simulado**) |
| Transcripción con Gemini y métricas locales (palabras por minuto, muletillas, silencios) | Implementado (requiere backend) |
| Análisis con IA: puntuación orientativa, fortalezas, correcciones con citas comprobadas, guion en Word | Implementado (requiere backend) |
| Preguntas del público con IA y evaluación de respuestas escritas | Implementado (requiere backend) |
| Historial local con audio, análisis, preguntas y evolución | Implementado |
| Ejemplo de demostración rotulado (para conocer las pantallas sin micrófono ni IA) | Implementado |
| Responder preguntas por voz, expositor 3D, personajes más diversos | Pendiente |

La puntuación es orientativa: no es una evaluación académica oficial. HearMe nunca inventa resultados de IA: si el
servidor no está disponible muestra «No disponible», y los datos de demostración están rotulados como tales.

## Tecnologías
- **Unity 6** (6000.4.1f1) con Universal Render Pipeline, C#, TextMeshPro e Input System.
- **Node.js + Express 5** (backend) con la **API de Gemini** de Google.
- Pruebas: Unity Test Framework (EditMode) y `node --test`.

## Estructura del repositorio
```
Assets/HearMe/
  Scripts/        Código C# de la aplicación (Core, Practice, Audio, AI, Results, History, UI)
  Editor/         Generadores de escenas, materiales y compilación (menú «HearMe» en Unity)
  Scenes/         MainMenu, PracticeSetup, Auditorium, Results, Analysis, Questions, History
  Art/            Modelos 3D, texturas, materiales, fuentes e íconos
  Tests/          Pruebas automáticas
  Documentation/  Documentación técnica
Packages/, ProjectSettings/   Configuración del proyecto Unity
backend/          Servidor Node.js/Express que conecta con Gemini (la clave va en backend/.env, no incluido)
docs/             Manual de instalación, manual de usuario, arquitectura e informe de pruebas
Evidencias/       Capturas y video demostrativo
```

## Requisitos
- **Ejecutar:** Windows 10/11 de 64 bits, 8 GB de RAM, GPU compatible con DirectX 11/12. Micrófono opcional.
- **Desarrollo:** Unity Hub + Unity **6000.4.1f1** (módulos Windows Build Support y, opcional, WebGL/Android).
- **IA (opcional):** Node.js 20 o superior, internet y una clave de la API de Gemini (Google AI Studio).

## Instalación y ejecución
### 1. Proyecto Unity
1. Clona o descarga este repositorio.
2. Unity Hub → **Add → Add project from disk** → elige la carpeta del repositorio.
3. La primera apertura importa modelos y texturas (varios minutos).
4. Abre `Assets/HearMe/Scenes/MainMenu.unity` y pulsa ▶.
5. Compilar: menú **HearMe → Compilar ejecutable (Windows)**. Pruebas: *Window → General → Test Runner → EditMode*.

### 2. Backend de IA (opcional)
```powershell
cd backend
npm install
copy .env.example .env   # abre .env y pega tu clave después de GEMINI_API_KEY=
npm start                # Servidor listo en http://localhost:3000
npm test                 # 27 pruebas con un Gemini simulado (no gastan cuota)
```
La clave vive solo en `backend/.env`, que está excluido de Git. Nunca va dentro de Unity.
Guía paso a paso: [`Assets/HearMe/Documentation/Guia_Clave_Gemini.md`](Assets/HearMe/Documentation/Guia_Clave_Gemini.md).

## Documentación
- [Manual de instalación](docs/Manual_Instalacion.md)
- [Manual de usuario](docs/Manual_Usuario.md)
- [Arquitectura](docs/Arquitectura.md)
- [Informe de pruebas](docs/Informe_de_pruebas.md)
- [Prototipo web: viabilidad y alcance](docs/Prototipo_Web.md)
- [Backend](backend/README.md)

## Capturas
| | |
|---|---|
| ![Configuración](Evidencias/Entrega/02_configuracion.png) | ![Vista del orador](Evidencias/Entrega/04_auditorio_vista_orador.png) |
| ![Vista general](Evidencias/Entrega/05_auditorio_vista_general.png) | ![Resultados](Evidencias/Entrega/07_resultados.png) |
| ![Análisis (ejemplo)](Evidencias/Entrega/08_analisis_ia_ejemplo.png) | ![Historial (ejemplo)](Evidencias/Entrega/11_historial_ejemplo.png) |

Las capturas de análisis, preguntas e historial muestran **datos de ejemplo**.
Video demostrativo: [`Evidencias/HearMe_recorrido_30s.mp4`](Evidencias/HearMe_recorrido_30s.mp4).

## Autoría
Danna Rueda — proyecto académico sin fines comerciales.

Recursos de terceros: personajes y animaciones de **Adobe Mixamo** (uso según los términos de Mixamo; se incluyen solo
para que el proyecto académico abra y funcione, no como recursos redistribuibles), fuentes **Sora** e **Inter** (SIL OFL)
e íconos **Material Icons** (Apache 2.0), con sus licencias en `Assets/HearMe/Art/Fonts`.
