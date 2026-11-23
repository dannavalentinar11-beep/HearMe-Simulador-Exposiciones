using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace HearMe.History
{
    /// <summary>
    /// Genera un documento de Word (.docx) sencillo sin librerías externas: un .docx es un ZIP con XML.
    /// Admite título, subtítulo, encabezados, párrafos y viñetas, con la tipografía y colores de HearMe.
    /// </summary>
    public class DocxWriter
    {
        private readonly StringBuilder body = new StringBuilder();

        public DocxWriter Title(string text) => Paragraph(text, size: 40, bold: true, color: "192C4A", spacingAfter: 120);
        public DocxWriter Subtitle(string text) => Paragraph(text, size: 22, color: "4DA89E", spacingAfter: 60);
        public DocxWriter Note(string text) => Paragraph(text, size: 18, italic: true, color: "6B7385", spacingAfter: 240);
        public DocxWriter Heading(string text) => Paragraph(text, size: 28, bold: true, color: "7765C5", spacingBefore: 240, spacingAfter: 80);
        public DocxWriter Text(string text) => Paragraph(text, size: 24, spacingAfter: 160);
        public DocxWriter Bullet(string text) => Paragraph("•  " + text, size: 22, spacingAfter: 80, indent: 360);

        private DocxWriter Paragraph(string text, int size, bool bold = false, bool italic = false, string color = "222222",
            int spacingBefore = 0, int spacingAfter = 120, int indent = 0)
        {
            body.Append("<w:p><w:pPr>");
            body.Append($"<w:spacing w:before=\"{spacingBefore}\" w:after=\"{spacingAfter}\" w:line=\"300\" w:lineRule=\"auto\"/>");
            if (indent > 0)
            {
                body.Append($"<w:ind w:left=\"{indent}\"/>");
            }

            body.Append("</w:pPr>");
            foreach (string line in (text ?? string.Empty).Replace("\r", string.Empty).Split('\n'))
            {
                body.Append("<w:r><w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\" w:cs=\"Calibri\"/>");
                if (bold)
                {
                    body.Append("<w:b/>");
                }

                if (italic)
                {
                    body.Append("<w:i/>");
                }

                body.Append($"<w:color w:val=\"{color}\"/><w:sz w:val=\"{size}\"/><w:szCs w:val=\"{size}\"/></w:rPr>");
                body.Append($"<w:t xml:space=\"preserve\">{SecurityElement.Escape(line)}</w:t></w:r>");
                body.Append("<w:r><w:br/></w:r>");
            }

            // Quita el último salto de línea añadido.
            body.Length -= "<w:r><w:br/></w:r>".Length;
            body.Append("</w:p>");
            return this;
        }

        public void Save(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            using FileStream stream = File.Create(path);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Create);
            Add(zip, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                "</Types>");
            Add(zip, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
                "</Relationships>");
            Add(zip, "word/document.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>" +
                body +
                "<w:sectPr><w:pgSz w:w=\"12240\" w:h=\"15840\"/><w:pgMar w:top=\"1440\" w:right=\"1440\" w:bottom=\"1440\" w:left=\"1440\" w:header=\"708\" w:footer=\"708\" w:gutter=\"0\"/></w:sectPr>" +
                "</w:body></w:document>");
        }

        private static void Add(ZipArchive zip, string name, string content)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
            writer.Write(content);
        }

        /// <summary>Lista de secciones del guion para construir el documento.</summary>
        public static DocxWriter ForScript(string title, string dateText, string introduction, IEnumerable<(string heading, string text)> sections,
            string conclusion, IEnumerable<string> tips)
        {
            var doc = new DocxWriter()
                .Title(title)
                .Subtitle($"HearMe · Práctica del {dateText}")
                .Note("Guion orientativo generado con Gemini a partir de tu exposición. Revísalo y completa los marcadores [entre corchetes] con tus propias fuentes.")
                .Heading("Introducción")
                .Text(introduction);
            int i = 1;
            foreach ((string heading, string text) in sections)
            {
                doc.Heading($"{i++}. {(string.IsNullOrWhiteSpace(heading) ? "Desarrollo" : heading)}").Text(text);
            }

            doc.Heading("Conclusión").Text(conclusion);
            bool hasTips = false;
            foreach (string tip in tips)
            {
                if (!hasTips)
                {
                    doc.Heading("Consejos para decirlo");
                    hasTips = true;
                }

                doc.Bullet(tip);
            }

            return doc;
        }
    }
}
