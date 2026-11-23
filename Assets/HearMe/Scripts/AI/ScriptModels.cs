using System;
using System.Text;

namespace HearMe.AI
{
    [Serializable]
    public class ScriptRequest
    {
        public string topic;
        public string modality;
        public int targetMinutes;
        public string transcript;
        public string[] corrections;
        public string[] improvements;
    }

    [Serializable]
    public class ScriptSection
    {
        public string heading;
        public string text;
    }

    /// <summary>Guion mejorado generado por Gemini a partir de las ideas del estudiante.</summary>
    [Serializable]
    public class ScriptResponse
    {
        public string model;
        public string title;
        public string introduction;
        public ScriptSection[] sections;
        public string conclusion;
        public string[] deliveryTips;

        /// <summary>Texto plano listo para guardar o imprimir.</summary>
        public string ToPlainText(string topic, string dateText)
        {
            var b = new StringBuilder();
            b.AppendLine($"GUION MEJORADO — {(string.IsNullOrWhiteSpace(title) ? topic : title)}");
            b.AppendLine($"HearMe · Práctica del {dateText}");
            b.AppendLine("Guion orientativo generado con Gemini a partir de tu exposición. Revísalo y completa los marcadores [entre corchetes] con tus propias fuentes.");
            b.AppendLine();
            b.AppendLine("INTRODUCCIÓN");
            b.AppendLine(introduction);
            b.AppendLine();
            if (sections != null)
            {
                int i = 1;
                foreach (ScriptSection s in sections)
                {
                    b.AppendLine($"{i++}. {(string.IsNullOrWhiteSpace(s.heading) ? "Desarrollo" : s.heading).ToUpperInvariant()}");
                    b.AppendLine(s.text);
                    b.AppendLine();
                }
            }

            b.AppendLine("CONCLUSIÓN");
            b.AppendLine(conclusion);
            if (deliveryTips != null && deliveryTips.Length > 0)
            {
                b.AppendLine();
                b.AppendLine("CONSEJOS PARA DECIRLO");
                foreach (string tip in deliveryTips)
                {
                    b.AppendLine($"• {tip}");
                }
            }

            return b.ToString();
        }
    }
}
