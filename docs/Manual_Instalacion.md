# Manual de instalación — HearMe

## A. Usar el simulador compilado (sin Unity)
1. Copia la carpeta **HEARME_WINDOWS_PORTABLE completa** (no solo el .exe: `HearMe.exe` necesita a su lado
   `UnityPlayer.dll`, `HearMe_Data\`, `MonoBleedingEdge\`, `D3D12\` y las DLL incluidas).
2. Doble clic en `Abrir HearMe.cmd` o en `HearMe\HearMe.exe`. No requiere instalación ni permisos de administrador.
3. Si Windows muestra «Windows protegió su PC»: «Más información» → «Ejecutar de todas formas» (el programa no está firmado).

## B. Abrir el proyecto fuente en Unity
1. Instala **Unity Hub** y el editor **Unity 6000.4.1f1** (módulo Windows Build Support).
2. Copia `03_CODIGO_FUENTE\HearMe` a una carpeta local.
3. Unity Hub → **Add → Add project from disk** → elige la carpeta `HearMe`.
4. La primera apertura reimporta modelos y texturas (varios minutos). Abre `Assets/HearMe/Scenes/MainMenu.unity` y pulsa ▶.
5. Menú **HearMe**: regenerar escenas, compilar (Windows / Android / Web) y pruebas.
   Pruebas: *Window > General > Test Runner > EditMode*.

## C. Configurar el backend de IA (04_BACKEND_IA)
1. Instala **Node.js 20+** (https://nodejs.org).
2. En la carpeta del backend ejecuta `npm install` (o abre `Iniciar servidor HearMe.cmd`, que lo hace solo la primera vez).
3. Copia `.env.example` como `.env`.
4. Abre `Iniciar servidor HearMe.cmd` y deja la ventana abierta. Debe decir `Servidor listo en http://localhost:3000`.
   Unity se conecta a `http://localhost:3000`.
5. Pruebas del servidor: `npm test` (usan un Gemini simulado; no gastan cuota).

## D. Configurar Gemini (sin incluir credenciales)
1. Entra a **https://aistudio.google.com/apikey** con tu cuenta de Google → **Create API key**.
2. Abre `.env` con el Bloc de notas y pega la clave después de `GEMINI_API_KEY=` (sin espacios ni comillas). Guarda.
3. `GEMINI_MODEL` puede quedar vacío: el servidor elige el modelo «flash» más reciente y usa respaldos si está saturado.
4. Seguridad: la clave vive solo en `.env` (excluido de Git y de esta entrega). Nunca va dentro de Unity.
   No la compartas en chats ni capturas; si se expone, bórrala en AI Studio y crea otra.
5. Sin clave, HearMe funciona igual y muestra «Análisis con IA no disponible» (nunca inventa resultados).
