using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HearMe.History
{
    /// <summary>Guarda el guion como archivo de texto en Documentos/HearMe/Guiones y permite abrir la carpeta.</summary>
    public static class ScriptExporter
    {
        public static string Folder
        {
            get
            {
                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (string.IsNullOrEmpty(documents))
                {
                    documents = Application.persistentDataPath; // Android u otros sistemas sin «Documentos».
                }

                return Path.Combine(documents, "HearMe", "Guiones");
            }
        }

        /// <summary>Guarda el guion como documento de Word (.docx) y devuelve la ruta completa.</summary>
        public static string SaveDocx(string topic, DateTime date, HearMe.AI.ScriptResponse script, string dateText)
        {
            Directory.CreateDirectory(Folder);
            string path = Path.ChangeExtension(FileBase(topic, date), ".docx");
            var sections = (script.sections ?? new HearMe.AI.ScriptSection[0]).Select(s => (s.heading, s.text));
            DocxWriter.ForScript(string.IsNullOrWhiteSpace(script.title) ? $"Guion: {topic}" : script.title, dateText,
                script.introduction, sections, script.conclusion, script.deliveryTips ?? new string[0]).Save(path);
            return path;
        }

        private static string FileBase(string topic, DateTime date)
        {
            string safeTopic = new string((topic ?? "practica").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
            if (safeTopic.Length > 60)
            {
                safeTopic = safeTopic.Substring(0, 60).Trim();
            }

            return Path.Combine(Folder, $"Guion - {safeTopic} - {date:yyyy-MM-dd HH-mm}.txt");
        }

        /// <summary>Escribe el guion y devuelve la ruta completa del archivo.</summary>
        public static string Save(string topic, DateTime date, string text)
        {
            Directory.CreateDirectory(Folder);
            string safeTopic = new string((topic ?? "practica").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
            if (safeTopic.Length > 60)
            {
                safeTopic = safeTopic.Substring(0, 60).Trim();
            }

            string path = Path.Combine(Folder, $"Guion - {safeTopic} - {date:yyyy-MM-dd HH-mm}.txt");
            File.WriteAllText(path, text, new System.Text.UTF8Encoding(true)); // Con BOM: el Bloc de notas muestra bien las tildes.
            return path;
        }

        public static void Open(string path)
        {
            if (HearMe.Core.WebPlatform.IsWeb)
            {
                // En el navegador no hay carpetas: el archivo se entrega como descarga.
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    HearMe.Core.WebPlatform.Download(Path.GetFileName(path), File.ReadAllBytes(path),
                        path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)
                            ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                            : "text/plain");
                }

                return;
            }

            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                Application.OpenURL(new Uri(path).AbsoluteUri);
            }
        }

        public static void OpenFolder()
        {
            Directory.CreateDirectory(Folder);
            Application.OpenURL(new Uri(Folder).AbsoluteUri);
        }
    }
}
