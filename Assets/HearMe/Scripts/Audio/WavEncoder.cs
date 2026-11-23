using System;
using System.IO;
using System.Text;

namespace HearMe.Audio
{
    /// <summary>Convierte PCM 16 bits mono a un archivo WAV en memoria (para enviarlo al servidor).</summary>
    public static class WavEncoder
    {
        public static byte[] Encode(short[] samples, int sampleRate)
        {
            if (samples == null)
            {
                throw new ArgumentNullException(nameof(samples));
            }

            int dataBytes = samples.Length * 2;
            using var stream = new MemoryStream(44 + dataBytes);
            using var writer = new BinaryWriter(stream, Encoding.ASCII);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);                 // Tamaño del bloque fmt
            writer.Write((short)1);           // PCM
            writer.Write((short)1);           // Mono
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2);     // Bytes por segundo
            writer.Write((short)2);           // Bytes por muestra
            writer.Write((short)16);          // Bits por muestra
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);
            foreach (short sample in samples)
            {
                writer.Write(sample);
            }

            writer.Flush();
            return stream.ToArray();
        }
    }
}
