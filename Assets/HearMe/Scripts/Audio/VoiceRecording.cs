namespace HearMe.Audio
{
    /// <summary>
    /// Grabación de una exposición: audio PCM 16 bits mono en memoria y resumen de actividad de voz.
    /// Vive solo mientras la aplicación está abierta (no se guarda en disco).
    /// </summary>
    public class VoiceRecording
    {
        public VoiceRecording(short[] samples, int sampleRate, VoiceActivitySummary activity, bool interrupted)
        {
            Samples = samples;
            SampleRate = sampleRate;
            Activity = activity;
            Interrupted = interrupted;
        }

        public short[] Samples { get; }
        public int SampleRate { get; }
        public VoiceActivitySummary Activity { get; }

        /// <summary>La grabación se cortó antes de finalizar (micrófono desconectado o error).</summary>
        public bool Interrupted { get; }

        public double DurationSeconds => SampleRate > 0 ? Samples.Length / (double)SampleRate : 0;
    }
}
