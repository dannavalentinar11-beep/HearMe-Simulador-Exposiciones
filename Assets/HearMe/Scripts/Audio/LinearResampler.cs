using System;

namespace HearMe.Audio
{
    /// <summary>
    /// Convierte audio de la frecuencia del micrófono (p. ej. 48 kHz) a 16 kHz por interpolación lineal,
    /// conservando el estado entre trozos. 16 kHz basta para voz y ocupa un tercio de memoria.
    /// </summary>
    public class LinearResampler
    {
        private readonly double step;
        private double position; // Posición fraccionaria dentro del trozo actual (puede empezar en el anterior).
        private float previous;
        private bool hasPrevious;
        private float[] output = new float[4096];

        public LinearResampler(int inputRate, int outputRate)
        {
            if (inputRate <= 0 || outputRate <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(inputRate));
            }

            InputRate = inputRate;
            OutputRate = outputRate;
            step = inputRate / (double)outputRate;
        }

        public int InputRate { get; }
        public int OutputRate { get; }
        public bool IsPassThrough => InputRate == OutputRate;

        /// <summary>Devuelve el arreglo de salida (reutilizado) y la cantidad de muestras válidas.</summary>
        public float[] Process(float[] input, int count, out int produced)
        {
            produced = 0;
            if (count <= 0)
            {
                return output;
            }

            if (IsPassThrough)
            {
                EnsureCapacity(count);
                Array.Copy(input, output, count);
                produced = count;
                return output;
            }

            EnsureCapacity((int)(count / step) + 2);
            // Índice -1 representa la última muestra del trozo anterior.
            while (true)
            {
                int index = (int)Math.Floor(position);
                if (index + 1 >= count)
                {
                    break;
                }

                float a = index < 0 ? (hasPrevious ? previous : input[0]) : input[index];
                float b = input[index + 1];
                float t = (float)(position - index);
                output[produced++] = a + (b - a) * t;
                position += step;
            }

            position -= count;
            previous = input[count - 1];
            hasPrevious = true;
            return output;
        }

        private void EnsureCapacity(int size)
        {
            if (output.Length < size)
            {
                output = new float[Math.Max(size, output.Length * 2)];
            }
        }
    }
}
