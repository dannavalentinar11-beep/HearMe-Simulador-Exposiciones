using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HearMe.Audio;
using UnityEngine;

namespace HearMe.History
{
    /// <summary>
    /// Historial de prácticas guardado solo en este equipo, en la carpeta de datos de HearMe:
    /// Historial/&lt;id&gt;/practica.json y, si el estudiante lo permitió, audio.wav.
    /// </summary>
    public static class PracticeHistory
    {
        private const string RecordFile = "practica.json";
        private const string AudioFile = "audio.wav";

        /// <summary>Carpeta raíz (se puede cambiar en pruebas).</summary>
        public static string Root
        {
            get => root ??= Path.Combine(Application.persistentDataPath, "Historial");
            set => root = value;
        }

        private static string root;

        public static string FolderOf(string id) => Path.Combine(Root, id);
        public static string AudioPathOf(string id) => Path.Combine(FolderOf(id), AudioFile);

        public static PracticeRecord CreateFor(HearMe.Practice.PracticeResult result)
        {
            DateTime now = DateTime.Now;
            return new PracticeRecord
            {
                id = now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6),
                savedAtTicks = now.Ticks,
                result = result,
            };
        }

        public static void Save(PracticeRecord record)
        {
            if (record == null || string.IsNullOrEmpty(record.id))
            {
                throw new ArgumentException("Registro de práctica inválido.");
            }

            string folder = FolderOf(record.id);
            Directory.CreateDirectory(folder);
            string target = Path.Combine(folder, RecordFile);
            string temp = target + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(record, true));
            if (File.Exists(target))
            {
                File.Delete(target);
            }

            File.Move(temp, target); // Escritura atómica: nunca queda un archivo a medias.
            HearMe.Core.WebPlatform.SyncFiles();
        }

        public static void SaveAudio(string id, VoiceRecording recording)
        {
            Directory.CreateDirectory(FolderOf(id));
            File.WriteAllBytes(AudioPathOf(id), WavEncoder.Encode(recording.Samples, recording.SampleRate));
            HearMe.Core.WebPlatform.SyncFiles();
        }

        public static PracticeRecord Load(string id)
        {
            string path = Path.Combine(FolderOf(id), RecordFile);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                PracticeRecord record = JsonUtility.FromJson<PracticeRecord>(File.ReadAllText(path));
                if (record != null)
                {
                    record.hasAudio = record.hasAudio && File.Exists(AudioPathOf(id));
                }

                return record;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[HearMe] No se pudo leer la práctica {id}: {exception.Message}");
                return null;
            }
        }

        /// <summary>Prácticas guardadas, de la más reciente a la más antigua. Las dañadas se omiten.</summary>
        public static List<PracticeRecord> LoadAll()
        {
            if (!Directory.Exists(Root))
            {
                return new List<PracticeRecord>();
            }

            return Directory.GetDirectories(Root)
                .Select(dir => Load(Path.GetFileName(dir)))
                .Where(r => r != null && r.result != null)
                .OrderByDescending(r => r.Date)
                .ToList();
        }

        /// <summary>Aplica un cambio al registro guardado (transcripción, análisis, guion).</summary>
        public static PracticeRecord Update(string id, Action<PracticeRecord> change)
        {
            PracticeRecord record = string.IsNullOrEmpty(id) ? null : Load(id);
            if (record == null)
            {
                return null;
            }

            try
            {
                change(record);
                Save(record);
                return record;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[HearMe] No se pudo actualizar la práctica {id} en el historial: {exception.Message}");
                return null;
            }
        }

        public static void Delete(string id)
        {
            string folder = FolderOf(id);
            if (!string.IsNullOrEmpty(id) && Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
                HearMe.Core.WebPlatform.SyncFiles();
            }
        }
    }
}
