using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace HearMe.Audio
{
    /// <summary>
    /// Captura del micrófono con la API de Unity.
    /// - Prueba: mide el nivel sin guardar nada (para comprobar el micrófono antes de empezar).
    /// - Grabación: guarda el audio en memoria y analiza la actividad de voz.
    /// - Pausa: apaga el micrófono (no se capta nada mientras la exposición está en pausa).
    /// Informa los errores del dispositivo con mensajes para el estudiante.
    /// </summary>
    public class MicrophoneRecorder : MonoBehaviour
    {
        public enum Mode
        {
            Off,
            Testing,
            Recording,
            Paused,
        }

        private const string DevicePref = "hearme.mic.device";
        private const int PreferredSampleRate = 16000; // Suficiente para voz y para transcripción.
        private const int LoopSeconds = 10;
        private const double NoSignalWarningSeconds = 3.0;
        private const string WebDeviceName = "Micrófono del navegador";

        private AudioClip clip;
        private int deviceRate = PreferredSampleRate;
        private LinearResampler resampler;
        private string activeDevice;
        private int lastPosition;
        private PcmBuffer buffer;
        private VoiceActivityAnalyzer analyzer;
        private bool interrupted;
        private bool noSignalWarned;
        private double testSeconds;
        private VoiceActivityAnalyzer testAnalyzer;

        public event Action<string> ErrorRaised;
        public event Action<string> WarningRaised;
        public event Action ModeChanged;

        public Mode CurrentMode { get; private set; } = Mode.Off;

        /// <summary>Nivel de entrada entre 0 y 1 (escala logarítmica, -60 dB a -10 dB).</summary>
        public float Level { get; private set; }

        public bool IsSpeaking => analyzer != null && CurrentMode == Mode.Recording ? analyzer.IsSpeaking : testAnalyzer != null && testAnalyzer.IsSpeaking;
        /// <summary>Frecuencia del audio guardado (siempre 16 kHz, se convierte desde la del micrófono).</summary>
        public int SampleRate => PreferredSampleRate;
        public double RecordedSeconds => buffer != null && SampleRate > 0 ? buffer.Length / (double)SampleRate : 0;

        public static bool IsSupported
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return HearMe.Core.WebPlatform.MicSupported;
#else
                return true;
#endif
            }
        }

        public static string[] Devices
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return HearMe.Core.WebPlatform.MicSupported ? new[] { WebDeviceName } : Array.Empty<string>();
#else
                return Microphone.devices;
#endif
            }
        }

        /// <summary>Micrófono elegido (se recuerda entre sesiones). Si ya no existe, se usa el primero disponible.</summary>
        public static string SelectedDevice
        {
            get
            {
                string[] devices = Devices;
                if (devices.Length == 0)
                {
                    return null;
                }

                string saved = PlayerPrefs.GetString(DevicePref, string.Empty);
                return Array.IndexOf(devices, saved) >= 0 ? saved : devices[0];
            }
            set
            {
                PlayerPrefs.SetString(DevicePref, value ?? string.Empty);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Pide permiso de micrófono al sistema cuando hace falta (Android). En Windows el acceso lo controla la privacidad del sistema.</summary>
        public static void RequestPermission(Action<bool> onResult)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                onResult(true);
                return;
            }

            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => onResult(true);
            callbacks.PermissionDenied += _ => onResult(false);
            callbacks.PermissionDeniedAndDontAskAgain += _ => onResult(false);
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
#else
            onResult(IsSupported);
#endif
        }

        // ---------- Prueba del micrófono (no guarda audio) ----------

        public bool StartTest()
        {
            if (CurrentMode == Mode.Testing)
            {
                return true;
            }

            if (CurrentMode != Mode.Off || !OpenDevice())
            {
                return false;
            }

            testSeconds = 0;
            noSignalWarned = false;
            testAnalyzer = new VoiceActivityAnalyzer(SampleRate);
            SetMode(Mode.Testing);
            return true;
        }

        public void StopTest()
        {
            if (CurrentMode == Mode.Testing)
            {
                CloseDevice();
                testAnalyzer = null;
                SetMode(Mode.Off);
            }
        }

        // ---------- Grabación de la exposición ----------

        public bool BeginRecording()
        {
            if (CurrentMode == Mode.Testing)
            {
                CloseDevice();
            }

            if (!OpenDevice())
            {
                SetMode(Mode.Off);
                return false;
            }

            buffer = new PcmBuffer(SampleRate * 60);
            analyzer = new VoiceActivityAnalyzer(SampleRate);
            interrupted = false;
            noSignalWarned = false;
            SetMode(Mode.Recording);
            Debug.Log($"[HearMe] Grabación iniciada con «{activeDevice}» ({deviceRate} Hz, se guarda a {SampleRate} Hz).");
            return true;
        }

        public void PauseRecording()
        {
            if (CurrentMode != Mode.Recording)
            {
                return;
            }

            ReadAvailable(store: true);
            CloseDevice();
            Level = 0;
            SetMode(Mode.Paused);
        }

        public void ResumeRecording()
        {
            if (CurrentMode != Mode.Paused)
            {
                return;
            }

            if (!OpenDevice())
            {
                interrupted = true;
                SetMode(Mode.Off);
                return;
            }

            SetMode(Mode.Recording);
        }

        /// <summary>Termina la grabación y devuelve el audio (o null si no se grabó nada).</summary>
        public VoiceRecording StopRecording()
        {
            if (CurrentMode == Mode.Recording)
            {
                ReadAvailable(store: true);
            }

            CloseDevice();
            Level = 0;
            VoiceRecording recording = null;
            if (buffer != null && buffer.Length > 0)
            {
                // La actividad de voz se calcula sobre la grabación completa: es el mismo audio que se guarda y se
                // envía a la IA (en la versión web el conteo en vivo resultó poco confiable).
                short[] samples = buffer.ToArray();
                recording = new VoiceRecording(samples, SampleRate, AnalyzeRecording(samples, SampleRate), interrupted);
                Debug.Log($"[HearMe] Grabación terminada: {recording.DurationSeconds:0.0} s, voz ~{recording.Activity.speakingSeconds:0.0} s, " +
                          $"{recording.Activity.longSilenceCount} silencio(s) largo(s).");
            }

            buffer = null;
            analyzer = null;
            SetMode(Mode.Off);
            return recording;
        }

        // ---------- Lectura continua ----------

        private void Update()
        {
            if (CurrentMode == Mode.Testing || CurrentMode == Mode.Recording)
            {
                if (!DeviceStillRecording())
                {
                    HandleDeviceLost();
                    return;
                }

                ReadAvailable(store: CurrentMode == Mode.Recording);
                CheckNoSignal();
            }
        }

        private void ReadAvailable(bool store)
        {
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if (clip == null)
            {
                return;
            }

            int position = Microphone.GetPosition(activeDevice);
            if (position < 0)
            {
                return;
            }

            int available = position - lastPosition;
            if (available < 0)
            {
                available += clip.samples;
            }

            if (available == 0)
            {
                return;
            }

            var slice = new float[available]; // GetData lee exactamente la longitud del arreglo.
            clip.GetData(slice, lastPosition); // GetData continúa desde el inicio del clip si llega al final.
            lastPosition = position;

            Level = ToLevel(Rms(slice, available));
            float[] converted = resampler.Process(slice, available, out int produced);
            if (store)
            {
                buffer.Append(converted, produced);
                analyzer.Feed(converted, produced);
            }
            else if (testAnalyzer != null)
            {
                testAnalyzer.Feed(converted, produced);
                testSeconds += produced / (double)SampleRate;
            }
#else
            int available = HearMe.Core.WebPlatform.MicAvailable;
            if (activeDevice == null || available <= 0)
            {
                return;
            }

            var slice = new float[available];
            int read = HearMe.Core.WebPlatform.MicRead(slice);
            if (read <= 0)
            {
                return;
            }

            for (int i = 0; i < read; i++)
            {
                if (float.IsNaN(slice[i]) || float.IsInfinity(slice[i]))
                {
                    slice[i] = 0f; // Protección: una muestra inválida volvería NaN el nivel y la detección de voz.
                }
            }

            Level = ToLevel(Rms(slice, read));
            float[] converted = resampler.Process(slice, read, out int produced);
            if (store)
            {
                buffer.Append(converted, produced);
                analyzer.Feed(converted, produced);
            }
            else if (testAnalyzer != null)
            {
                testAnalyzer.Feed(converted, produced);
                testSeconds += produced / (double)SampleRate;
            }
#endif
        }

        private void CheckNoSignal()
        {
            VoiceActivityAnalyzer source = CurrentMode == Mode.Recording ? analyzer : testAnalyzer;
            double seconds = CurrentMode == Mode.Recording ? RecordedSeconds : testSeconds;
            if (!noSignalWarned && source != null && seconds >= NoSignalWarningSeconds && !source.HasSignal)
            {
                noSignalWarned = true;
                WarningRaised?.Invoke(HearMe.Core.WebPlatform.IsWeb
                    ? "No llega sonido del micrófono. Revisa que no esté silenciado y que el navegador tenga permiso (ícono junto a la dirección de la página)."
                    : "No llega sonido del micrófono. Revisa que no esté silenciado y que Windows permita el acceso al micrófono (Configuración > Privacidad > Micrófono).");
            }
        }

        private void HandleDeviceLost()
        {
            bool wasRecording = CurrentMode == Mode.Recording;
            string webReason = WebFailureMessage(); // Se lee antes de cerrar: cerrar reinicia el estado del navegador.
            interrupted = wasRecording;
            CloseDevice();
            Level = 0;
            // Lo grabado hasta aquí se conserva en el búfer y se entrega al finalizar.
            SetMode(Mode.Off);

            if (webReason != null)
            {
                ErrorRaised?.Invoke(webReason + (wasRecording ? " La exposición continúa sin grabación; se conserva lo grabado hasta ahora." : " Puedes practicar sin grabar."));
                return;
            }

            ErrorRaised?.Invoke(wasRecording
                ? "Se perdió la conexión con el micrófono. La exposición continúa sin grabación; se conserva lo grabado hasta ahora."
                : "Se perdió la conexión con el micrófono. Conéctalo de nuevo o practica sin grabación.");
        }

        // ---------- Dispositivo ----------

        private bool OpenDevice()
        {
            if (!IsSupported)
            {
                ErrorRaised?.Invoke("Este navegador no permite grabar el micrófono. Usa Chrome, Edge o Firefox actualizados, o la versión para Windows.");
                return false;
            }

#if !(UNITY_WEBGL && !UNITY_EDITOR)
            string device = SelectedDevice;
            if (device == null)
            {
                ErrorRaised?.Invoke("No se encontró ningún micrófono. Conecta uno o practica sin grabación.");
                return false;
            }

            Microphone.GetDeviceCaps(device, out int minFrequency, out int maxFrequency);
            deviceRate = minFrequency == 0 && maxFrequency == 0
                ? PreferredSampleRate
                : Mathf.Clamp(PreferredSampleRate, minFrequency, maxFrequency);

            clip = Microphone.Start(device, true, LoopSeconds, deviceRate);
            resampler = new LinearResampler(deviceRate, SampleRate);
            if (clip == null)
            {
                ErrorRaised?.Invoke($"No se pudo abrir el micrófono «{device}». Puede estar en uso por otra aplicación o bloqueado por la privacidad del sistema.");
                return false;
            }

            activeDevice = device;
            lastPosition = 0;
            return true;
#else
            HearMe.Core.WebPlatform.MicStart(); // El navegador pide permiso la primera vez; los errores llegan después.
            resampler = new LinearResampler(SampleRate, SampleRate);
            activeDevice = WebDeviceName;
            return true;
#endif
        }

        private void CloseDevice()
        {
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if (activeDevice != null && Microphone.IsRecording(activeDevice))
            {
                Microphone.End(activeDevice);
            }
#else
            if (activeDevice != null)
            {
                HearMe.Core.WebPlatform.MicStop();
            }
#endif
            if (clip != null)
            {
                Destroy(clip);
                clip = null;
            }

            activeDevice = null;
        }

        private bool DeviceStillRecording()
        {
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            return activeDevice != null && Microphone.IsRecording(activeDevice);
#else
            HearMe.Core.WebPlatform.MicState state = HearMe.Core.WebPlatform.MicCurrentState;
            return activeDevice != null && (state == HearMe.Core.WebPlatform.MicState.Requesting || state == HearMe.Core.WebPlatform.MicState.Recording);
#endif
        }

        /// <summary>Motivo del fallo del micrófono en el navegador (null fuera de la web).</summary>
        private static string WebFailureMessage()
        {
            if (!HearMe.Core.WebPlatform.IsWeb)
            {
                return null;
            }

            switch (HearMe.Core.WebPlatform.MicCurrentState)
            {
                case HearMe.Core.WebPlatform.MicState.Denied:
                    return "El navegador no dio permiso para usar el micrófono. Pulsa el ícono junto a la dirección de la página y permite el micrófono.";
                case HearMe.Core.WebPlatform.MicState.NoDevice:
                    return "No se encontró ningún micrófono en este equipo.";
                default:
                    return "El navegador cerró el micrófono.";
            }
        }

        private void SetMode(Mode mode)
        {
            if (CurrentMode == mode)
            {
                return;
            }

            CurrentMode = mode;
            ModeChanged?.Invoke();
        }

        private void OnDisable()
        {
            CloseDevice();
            CurrentMode = Mode.Off;
        }

        /// <summary>Actividad de voz de una grabación completa (PCM 16 bits).</summary>
        public static VoiceActivitySummary AnalyzeRecording(short[] samples, int sampleRate)
        {
            var analyzer = new VoiceActivityAnalyzer(sampleRate);
            var chunk = new float[4096];
            for (int offset = 0; offset < samples.Length; offset += chunk.Length)
            {
                int count = Math.Min(chunk.Length, samples.Length - offset);
                for (int i = 0; i < count; i++)
                {
                    chunk[i] = samples[offset + i] / 32768f;
                }

                analyzer.Feed(chunk, count);
            }

            return analyzer.Summary();
        }

        private static float Rms(float[] samples, int count)
        {
            double sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum += samples[i] * samples[i];
            }

            return count > 0 ? (float)Math.Sqrt(sum / count) : 0f;
        }

        private static float ToLevel(float rms)
        {
            if (rms <= 1e-6f)
            {
                return 0f;
            }

            float db = 20f * Mathf.Log10(rms);
            return Mathf.Clamp01((db + 60f) / 50f);
        }
    }
}
