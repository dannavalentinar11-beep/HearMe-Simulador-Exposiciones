namespace HearMe.Practice
{
    /// <summary>Qué pasó con la grabación de voz en una sesión.</summary>
    public enum VoiceCaptureStatus
    {
        /// <summary>El estudiante eligió practicar sin grabar.</summary>
        NotRequested = 0,

        /// <summary>Se grabó toda la exposición.</summary>
        Recorded = 1,

        /// <summary>Se grabó una parte: el micrófono falló o se desconectó.</summary>
        Interrupted = 2,

        /// <summary>Se pidió grabar pero no se pudo (sin micrófono, sin permiso, versión web).</summary>
        Unavailable = 3,
    }
}
