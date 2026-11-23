using System;
using System.Text;
using UnityEngine;

namespace HearMe.Audio
{
    /// <summary>Lee un WAV PCM 16 bits mono (el formato que guarda HearMe) y lo convierte en AudioClip para escucharlo.</summary>
    public static class WavDecoder
    {
        public static AudioClip ToClip(byte[] wav, string name)
        {
            if (wav == null || wav.Length < 44 || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF" || Encoding.ASCII.GetString(wav, 8, 4) != "WAVE")
            {
                throw new FormatException("El archivo de audio no es un WAV válido.");
            }

            int channels = 1;
            int sampleRate = 16000;
            int bits = 16;
            int offset = 12;
            while (offset + 8 <= wav.Length)
            {
                string id = Encoding.ASCII.GetString(wav, offset, 4);
                int size = BitConverter.ToInt32(wav, offset + 4);
                if (id == "fmt ")
                {
                    channels = BitConverter.ToInt16(wav, offset + 10);
                    sampleRate = BitConverter.ToInt32(wav, offset + 12);
                    bits = BitConverter.ToInt16(wav, offset + 22);
                }
                else if (id == "data")
                {
                    if (bits != 16)
                    {
                        throw new FormatException("Solo se admite audio de 16 bits.");
                    }

                    int count = Math.Min(size, wav.Length - offset - 8) / 2;
                    var samples = new float[count];
                    for (int i = 0; i < count; i++)
                    {
                        samples[i] = BitConverter.ToInt16(wav, offset + 8 + i * 2) / 32768f;
                    }

                    AudioClip clip = AudioClip.Create(name, count / channels, channels, sampleRate, false);
                    clip.SetData(samples, 0);
                    return clip;
                }

                offset += 8 + size + (size % 2);
            }

            throw new FormatException("El archivo de audio no contiene datos.");
        }
    }
}
