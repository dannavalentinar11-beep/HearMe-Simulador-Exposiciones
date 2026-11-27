import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const envFile = path.join(root, '.env');

// La clave vive solo en backend/.env (excluido de Git).
if (existsSync(envFile)) {
  process.loadEnvFile(envFile);
}

export const config = Object.freeze({
  port: Number(process.env.PORT) || 3000,
  // Solo escucha en este equipo: Unity se conecta por localhost.
  host: process.env.HOST || '127.0.0.1',
  geminiApiKey: (process.env.GEMINI_API_KEY || '').trim(),
  geminiModel: (process.env.GEMINI_MODEL || '').trim(),
  // Solo para pruebas automatizadas con un servidor simulado; nunca se usa con estudiantes.
  geminiBaseUrl: (process.env.GEMINI_API_BASE || 'https://generativelanguage.googleapis.com').replace(/\/$/, ''),
  maxAudioBytes: 60 * 1024 * 1024,
  // Audios más grandes se suben con la API de archivos (el envío directo admite ~20 MB por petición).
  inlineAudioLimitBytes: 14 * 1024 * 1024,
  // Solo al publicar en internet: orígenes web permitidos (separados por comas) y límites de uso de la IA.
  allowedOrigins: (process.env.ALLOWED_ORIGINS || '').split(',').map((o) => o.trim().replace(/\/$/, '')).filter(Boolean),
  limitPerIpPerHour: Number(process.env.LIMIT_PER_IP_PER_HOUR) || 30,
  limitPerDay: Number(process.env.LIMIT_PER_DAY) || 300,
});

export const isPublic = () => config.allowedOrigins.length > 0;

export const isGeminiConfigured = () => config.geminiApiKey.length > 0;
