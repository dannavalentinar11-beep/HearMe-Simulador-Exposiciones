@echo off
chcp 65001 >nul
title Servidor HearMe
cd /d "%~dp0"

where node >nul 2>nul
if errorlevel 1 (
  echo No se encontro Node.js. Instalalo desde https://nodejs.org y vuelve a abrir este archivo.
  pause
  exit /b 1
)

if not exist node_modules (
  echo Instalando dependencias por primera vez...
  call npm install --no-audit --no-fund
)

if not exist .env (
  echo.
  echo Falta el archivo .env con tu clave de Gemini.
  echo Copia .env.example como .env y pega tu clave. Guia: Assets\HearMe\Documentation\Guia_Clave_Gemini.md
  echo El servidor arrancara igual, pero el analisis con IA aparecera como no disponible.
  echo.
)

echo Deja esta ventana abierta mientras usas HearMe. Para detener el servidor, cierrala.
node src/server.js
pause
