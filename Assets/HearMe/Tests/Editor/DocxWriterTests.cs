using System;
using System.IO;
using System.IO.Compression;
using System.Xml;
using HearMe.History;
using NUnit.Framework;

namespace HearMe.Tests
{
    /// <summary>El guion en Word: paquete .docx válido con el texto completo y caracteres especiales escapados.</summary>
    public class DocxWriterTests
    {
        [Test]
        public void WritesValidDocxWithScriptText()
        {
            string path = Path.Combine(Path.GetTempPath(), $"hearme_guion_{Guid.NewGuid():N}.docx");
            try
            {
                DocxWriter.ForScript("Marketing digital & empresas", "hoy",
                        "Buenas tardes. Hoy hablaré del «marketing digital».",
                        new[] { ("Alcance", "Llega a más clientes <menor costo> [agrega un dato]."), ("", "Segunda idea.\nCon salto de línea.") },
                        "En conclusión, adaptarse es clave.", new[] { "Haz una pausa antes de concluir." })
                    .Save(path);

                using ZipArchive zip = ZipFile.OpenRead(path);
                Assert.That(zip.GetEntry("[Content_Types].xml"), Is.Not.Null);
                Assert.That(zip.GetEntry("_rels/.rels"), Is.Not.Null);
                ZipArchiveEntry document = zip.GetEntry("word/document.xml");
                Assert.That(document, Is.Not.Null);

                var xml = new XmlDocument();
                using (Stream stream = document.Open())
                {
                    xml.Load(stream); // Lanza excepción si el XML no es válido.
                }

                string text = xml.InnerText;
                StringAssert.Contains("Marketing digital & empresas", text);
                StringAssert.Contains("Llega a más clientes <menor costo> [agrega un dato].", text);
                StringAssert.Contains("1. Alcance", text);
                StringAssert.Contains("2. Desarrollo", text);
                StringAssert.Contains("Consejos para decirlo", text);
                StringAssert.Contains("Haz una pausa antes de concluir.", text);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
