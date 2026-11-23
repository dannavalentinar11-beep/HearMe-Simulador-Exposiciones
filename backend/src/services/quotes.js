/**
 * Comprobación de citas: una cita solo se muestra si aparece literalmente en la transcripción
 * (ignorando mayúsculas, signos de puntuación y espacios). Así nunca se presentan frases inventadas
 * como si el estudiante las hubiera dicho.
 */
const normalize = (text) => text
  .toLowerCase()
  .replace(/[¿?¡!.,;:«»"“”'‘’()…\-—]/g, ' ')
  .replace(/\s+/g, ' ')
  .trim();

export function makeQuoteChecker(transcript) {
  const haystack = ` ${normalize(transcript)} `;
  return (quote) => {
    if (typeof quote !== 'string') return '';
    const clean = quote.trim().replace(/^["«“']+|["»”']+$/g, '').trim();
    const needle = normalize(clean);
    if (needle.split(' ').filter(Boolean).length < 2) return '';
    return haystack.includes(` ${needle} `) ? clean : '';
  };
}

export const countWords = (text) => (text.match(/[\p{L}\p{N}]+/gu) ?? []).length;
