import { HearMeError } from '../errors.js';

/**
 * Lee la cabecera de un WAV PCM y comprueba que sea el formato que envía HearMe
 * (PCM 16 bits mono). Devuelve la duración en segundos.
 */
export function inspectWav(buffer) {
  if (!Buffer.isBuffer(buffer) || buffer.length < 44) {
    throw new HearMeError(400, 'bad_audio', 'No se recibió audio.');
  }
  if (buffer.toString('ascii', 0, 4) !== 'RIFF' || buffer.toString('ascii', 8, 12) !== 'WAVE') {
    throw new HearMeError(400, 'bad_audio', 'El audio no es un archivo WAV válido.');
  }

  let offset = 12;
  let format = null;
  let dataBytes = 0;
  while (offset + 8 <= buffer.length) {
    const id = buffer.toString('ascii', offset, offset + 4);
    const size = buffer.readUInt32LE(offset + 4);
    if (id === 'fmt ') {
      format = {
        audioFormat: buffer.readUInt16LE(offset + 8),
        channels: buffer.readUInt16LE(offset + 10),
        sampleRate: buffer.readUInt32LE(offset + 12),
        bitsPerSample: buffer.readUInt16LE(offset + 22),
      };
    } else if (id === 'data') {
      dataBytes = Math.min(size, buffer.length - offset - 8);
      break;
    }
    offset += 8 + size + (size % 2);
  }

  if (!format || format.audioFormat !== 1 || format.bitsPerSample !== 16 || format.channels !== 1) {
    throw new HearMeError(400, 'bad_audio', 'Formato de audio no admitido (se espera PCM 16 bits mono).');
  }

  const seconds = dataBytes / (format.sampleRate * 2);
  if (seconds < 1) {
    throw new HearMeError(400, 'audio_too_short', 'La grabación es demasiado corta para transcribirla.');
  }

  return { ...format, seconds };
}
