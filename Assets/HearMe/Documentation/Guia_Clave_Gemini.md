# Cómo crear la clave de la API de Gemini para HearMe

HearMe usa Gemini (Google) para transcribir la exposición, analizar el discurso y generar preguntas.
La clave se guarda **solo en el servidor de HearMe** (`backend/.env`), nunca dentro de Unity ni en código público.

## Crear la clave (gratis, unos 3 minutos)

1. Entra a **https://aistudio.google.com** e inicia sesión con tu cuenta de Google.
2. Acepta los términos de Google AI Studio si es la primera vez.
3. En el menú de la izquierda, abre **Get API key** (Obtener clave de API).
4. Pulsa **Create API key** (Crear clave de API). Si te pregunta por un proyecto, elige «Create API key in new project».
5. Copia la clave que aparece (empieza por `AIza…`).

## Guardarla en HearMe

Cuando el servidor del Módulo 3 esté listo existirá el archivo `backend/.env.example`:

1. Copia `backend/.env.example` y renombra la copia a `backend/.env`.
2. Ábrelo con el Bloc de notas y pega tu clave después del signo igual:
   ```
   GEMINI_API_KEY=pega_aqui_tu_clave
   ```
3. Guarda el archivo. `backend/.env` está excluido de Git, así que no se sube a ningún repositorio.

## Cuidados

- **No compartas la clave** con nadie ni la pegues en el chat, en capturas o en documentos de entrega.
  Si se expone, bórrala en AI Studio y crea otra.
- **Plan gratuito:** tiene límites de uso por minuto y por día, suficientes para practicar.
  Según los términos de Google, en el plan gratuito el contenido enviado puede usarse para mejorar sus productos.
  HearMe lo explicará en la pantalla de consentimiento antes de grabar.
- Si la clave no está configurada, HearMe sigue funcionando (auditorio, temporizador, métricas locales)
  y muestra «Análisis con IA no disponible». Nunca muestra resultados inventados.
