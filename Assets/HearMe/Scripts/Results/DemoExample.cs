using System;
using HearMe.AI;
using HearMe.History;
using HearMe.Practice;

namespace HearMe.Results
{
    /// <summary>
    /// Datos de DEMOSTRACIÓN para recorrer análisis, preguntas e historial cuando no hay micrófono ni servidor de IA
    /// (por ejemplo, en la versión web). No provienen de Gemini ni de la voz del estudiante: todos los temas y
    /// resúmenes empiezan por «Ejemplo» y las pantallas muestran el aviso <see cref="Notice"/>.
    /// </summary>
    public static class DemoExample
    {
        public const string Topic = "Ejemplo: Marketing digital y su impacto en las empresas";
        public const string Notice = "<color=#E9A96B>DEMOSTRACIÓN · datos de ejemplo, no generados por Gemini</color>";
        private const string ExampleIdPrefix = "ejemplo-";

        /// <summary>Carga el ejemplo en la sesión actual y lo guarda en el historial (rotulado como ejemplo).</summary>
        public static void Load()
        {
            DateTime now = DateTime.Now;
            var result = new PracticeResult
            {
                topic = Topic,
                modality = PracticeModality.ClassPresentation,
                difficulty = PracticeDifficulty.Intermediate,
                targetMinutes = 1,
                durationSeconds = 58,
                recordedSeconds = 58,
                speakingSeconds = 51,
                voiceSignalDetected = true,
                voiceStatus = VoiceCaptureStatus.Recorded,
                longSilenceCount = 1,
                longestSilenceSeconds = 3.4,
                startedAtTicks = now.AddMinutes(-1).Ticks,
                finishedAtTicks = now.Ticks,
            };

            PracticeSessionStore.SetResult(result);
            PracticeSessionStore.SetTranscription(Transcription());
            PracticeSessionStore.SetAnalysis(Analysis());
            PracticeSessionStore.LastQuestions = Questions();
            PracticeSessionStore.IsDemo = true;

            PracticeRecord record = PracticeHistory.CreateFor(result);
            record.id = ExampleIdPrefix + record.id;
            record.hasTranscription = true;
            record.transcription = PracticeSessionStore.LastTranscription;
            record.hasAnalysis = true;
            record.analysis = PracticeSessionStore.LastAnalysis;
            record.overallScore = 84;
            record.hasQuestions = true;
            record.questions = PracticeSessionStore.LastQuestions;
            PracticeHistory.Save(record);
            PracticeSessionStore.CurrentRecordId = record.id;

            SeedOlderExamples(now);
        }

        /// <summary>Tres prácticas de ejemplo anteriores para mostrar la evolución (solo se crean una vez).</summary>
        private static void SeedOlderExamples(DateTime now)
        {
            foreach (PracticeRecord existing in PracticeHistory.LoadAll())
            {
                if (existing.id.StartsWith(ExampleIdPrefix + "previa", StringComparison.Ordinal))
                {
                    return;
                }
            }

            int[] scores = { 61, 70, 77 };
            for (int i = 0; i < scores.Length; i++)
            {
                DateTime when = now.AddDays(-(scores.Length - i) * 2);
                PracticeRecord old = PracticeHistory.CreateFor(new PracticeResult
                {
                    topic = i % 2 == 0 ? "Ejemplo: Energías renovables" : "Ejemplo: Inteligencia artificial en la educación",
                    targetMinutes = 3,
                    durationSeconds = 168 + i * 5,
                    startedAtTicks = when.Ticks,
                    finishedAtTicks = when.AddMinutes(3).Ticks,
                });
                old.id = $"{ExampleIdPrefix}previa{i}-{when:yyyyMMdd}";
                old.savedAtTicks = when.Ticks;
                old.hasAnalysis = true;
                old.overallScore = scores[i];
                old.analysis = new AnalysisResponse { summary = "Práctica de ejemplo.", clarity = new ScoredCriterion { score = scores[i], explanation = "Ejemplo." } };
                PracticeHistory.Save(old);
            }
        }

        private static TranscriptionResponse Transcription() => new TranscriptionResponse
        {
            model = "ejemplo (sin IA)",
            audioSeconds = 58,
            speechDetected = true,
            transcript = "Bueno, eh, buenas tardes a todos. Hoy les voy a hablar del marketing digital y su impacto en las empresas. " +
                         "Primero, el marketing digital permite llegar a muchos más clientes con un costo menor que la publicidad tradicional. " +
                         "Por ejemplo, una tienda pequeña puede vender por redes sociales a todo el país sin abrir nuevas sedes. " +
                         "Segundo, o sea, se pueden medir los resultados de cada campaña y saber qué anuncio funciona mejor. " +
                         "Tercero, las empresas pueden conversar directamente con sus clientes y recibir opiniones en tiempo real. " +
                         "En conclusión, las empresas que no se adaptan al mundo digital pierden oportunidades y clientes.",
        };

        private static AnalysisResponse Analysis() => new AnalysisResponse
        {
            model = "ejemplo (sin IA)",
            summary = "Ejemplo: exposición clara y ordenada; conviene profundizar los argumentos con datos.",
            clarity = new ScoredCriterion { score = 86, explanation = "El tema se entiende desde el inicio." },
            organization = new ScoredCriterion { score = 88, explanation = "Introducción, tres ideas numeradas y conclusión." },
            contentDevelopment = new ScoredCriterion { score = 72, explanation = "Argumentos correctos pero sin datos que los respalden." },
            structure = new StructureAnalysis
            {
                introduction = new StructurePart { present = true, quote = "Hoy les voy a hablar del marketing digital", comment = "Presenta el tema." },
                development = new StructurePart { present = true, quote = "una tienda pequeña puede vender por redes sociales", comment = "Usa un ejemplo concreto." },
                conclusion = new StructurePart { present = true, quote = "En conclusión, las empresas que no se adaptan", comment = "Cierre claro." },
                coherence = "Las ideas siguen un orden lógico con conectores de orden.",
            },
            strengths = new[] { new Strength { text = "Usa un ejemplo concreto y cercano.", quote = "una tienda pequeña puede vender por redes sociales" } },
            improvements = new[] { "Evitar muletillas al iniciar y entre argumentos.", "Respaldar la medición de resultados con un dato." },
            corrections = new[]
            {
                new Correction
                {
                    issue = "Muletilla en el segundo argumento", why = "Resta formalidad y seguridad.", how = "Usa un conector de orden.",
                    originalQuote = "Segundo, o sea, se pueden medir los resultados", improvedVersion = "En segundo lugar, es posible medir los resultados de cada campaña.",
                },
            },
            nextPractice = new[] { "Graba tu introducción tres veces sin muletillas.", "Prepara un dato para cada argumento." },
        };

        private static QuestionAnswer[] Questions() => new[]
        {
            new QuestionAnswer
            {
                question = new AudienceQuestion { question = "¿Qué indicadores usarías para saber qué anuncio funciona mejor?", focus = "evidencia", level = "intermedia", basedOn = "medir los resultados de cada campaña" },
                answer = "Revisaría las ventas que genera cada anuncio y cuántas personas hacen clic.",
                evaluated = true,
                feedback = new AnswerFeedback
                {
                    relevance = 88, clarity = 82, coherence = 80, argumentation = 64,
                    summary = "Ejemplo: responde la pregunta con dos indicadores, pero no explica cómo compararlos.",
                    correct = new[] { "Relaciona el anuncio con las ventas." },
                    incomplete = new[] { "No menciona el costo de cada venta." },
                    conceptualErrors = new string[0],
                    recommendations = new[] { "Agrega el costo por adquisición como tercer indicador." },
                    improvedAnswer = "Compararía las ventas, la tasa de clics y el costo por cada venta de cada anuncio [agrega un dato de tu fuente].",
                },
            },
            new QuestionAnswer { question = new AudienceQuestion { question = "¿Qué riesgos tiene depender solo de las redes sociales para vender?", focus = "vacío conceptual", level = "avanzada", basedOn = "vender por redes sociales" } },
            new QuestionAnswer { question = new AudienceQuestion { question = "¿Cómo ayuda la conversación directa a mejorar la confianza en la marca?", focus = "comprensión", level = "básica", basedOn = "conversar con sus clientes" } },
        };
    }
}
