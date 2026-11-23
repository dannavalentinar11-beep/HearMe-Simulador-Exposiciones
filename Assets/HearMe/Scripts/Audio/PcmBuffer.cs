using System;

namespace HearMe.Audio
{
    /// <summary>
    /// Audio grabado en memoria como PCM de 16 bits mono (la mitad de memoria que float).
    /// 20 minutos a 16 kHz ocupan unos 38 MB. No se escribe en disco.
    /// </summary>
    public class PcmBuffer
    {
        private short[] data;

        public PcmBuffer(int initialCapacity = 16000 * 60)
        {
            data = new short[Math.Max(1024, initialCapacity)];
        }

        public int Length { get; private set; }

        public void Append(float[] samples, int count)
        {
            EnsureCapacity(Length + count);
            for (int i = 0; i < count; i++)
            {
                float s = samples[i];
                if (s > 1f) s = 1f;
                else if (s < -1f) s = -1f;
                data[Length + i] = (short)(s * short.MaxValue);
            }

            Length += count;
        }

        public short[] ToArray()
        {
            var copy = new short[Length];
            Array.Copy(data, copy, Length);
            return copy;
        }

        public void Clear()
        {
            Length = 0;
        }

        private void EnsureCapacity(int needed)
        {
            if (needed <= data.Length)
            {
                return;
            }

            int size = data.Length;
            while (size < needed)
            {
                size *= 2;
            }

            Array.Resize(ref data, size);
        }
    }
}
