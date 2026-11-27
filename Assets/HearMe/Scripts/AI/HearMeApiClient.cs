using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace HearMe.AI
{
    /// <summary>
    /// Cliente del servidor de HearMe (backend Node.js). Unity nunca conoce la clave de Gemini:
    /// solo la dirección del servidor (por defecto http://localhost:3000, configurable en PlayerPrefs).
    /// </summary>
    public static class HearMeApiClient
    {
        private const string UrlPref = "hearme.api.url";
        public const string DefaultBaseUrl = "http://localhost:3000";

        /// <summary>Espera máxima de las peticiones a la IA: en la web el servidor gratuito y los modelos de respaldo pueden tardar más.</summary>
        private static int AiTimeoutSeconds => HearMe.Core.WebPlatform.IsWeb ? 320 : 180;

        public static string BaseUrl
        {
            get
            {
                // En la web, la dirección del servidor en internet viene de index.html (window.HEARME_API_URL).
                string web = HearMe.Core.WebPlatform.ApiUrl;
                return (string.IsNullOrWhiteSpace(web) ? PlayerPrefs.GetString(UrlPref, DefaultBaseUrl) : web).Trim().TrimEnd('/');
            }
            set
            {
                PlayerPrefs.SetString(UrlPref, value);
                PlayerPrefs.Save();
            }
        }

        public static async Awaitable<ApiResult<HealthResponse>> HealthAsync()
        {
            using UnityWebRequest request = UnityWebRequest.Get($"{BaseUrl}/api/health");
            // El servidor gratuito en internet se apaga sin uso y tarda hasta ~1 minuto en despertar.
            request.timeout = HearMe.Core.WebPlatform.IsWeb ? 90 : 8;
            return await SendAsync<HealthResponse>(request);
        }

        public static async Awaitable<ApiResult<TranscriptionResponse>> TranscribeAsync(byte[] wav)
        {
            using var request = new UnityWebRequest($"{BaseUrl}/api/transcribe", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(wav) { contentType = "audio/wav" },
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 300,
            };
            request.SetRequestHeader("Content-Type", "audio/wav");
            return await SendAsync<TranscriptionResponse>(request);
        }

        public static async Awaitable<ApiResult<AnalysisResponse>> AnalyzeAsync(AnalysisRequest analysisRequest)
        {
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(analysisRequest));
            using var request = new UnityWebRequest($"{BaseUrl}/api/analyze", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(body) { contentType = "application/json" },
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = AiTimeoutSeconds,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            return await SendAsync<AnalysisResponse>(request);
        }

        public static async Awaitable<ApiResult<ScriptResponse>> ScriptAsync(ScriptRequest scriptRequest)
        {
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(scriptRequest));
            using var request = new UnityWebRequest($"{BaseUrl}/api/script", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(body) { contentType = "application/json" },
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = AiTimeoutSeconds,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            return await SendAsync<ScriptResponse>(request);
        }

        public static Awaitable<ApiResult<QuestionsResponse>> QuestionsAsync(QuestionsRequest body) => PostJsonAsync<QuestionsResponse>("/api/questions", body);

        public static Awaitable<ApiResult<AnswerFeedback>> AnswerAsync(AnswerRequest body) => PostJsonAsync<AnswerFeedback>("/api/answer", body);

        private static async Awaitable<ApiResult<T>> PostJsonAsync<T>(string path, object payload) where T : class
        {
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using var request = new UnityWebRequest($"{BaseUrl}{path}", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(body) { contentType = "application/json" },
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = AiTimeoutSeconds,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            return await SendAsync<T>(request);
        }

        private static async Awaitable<ApiResult<T>> SendAsync<T>(UnityWebRequest request) where T : class
        {
            try
            {
                await request.SendWebRequest();
            }
            catch (Exception)
            {
                // Unity lanza excepción si la petición falla; el detalle se lee abajo desde la petición.
            }

            string body = request.downloadHandler?.text ?? string.Empty;
            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                return ApiResult<T>.Fail("server_offline", HearMe.Core.WebPlatform.IsWeb
                    ? "No se pudo conectar con el servidor de IA en línea. Revisa tu conexión a internet y vuelve a intentarlo en un minuto."
                    : "No se pudo conectar con el servidor de HearMe. Inícialo con «Iniciar servidor HearMe» (carpeta backend) y vuelve a intentarlo.");
            }

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    T data = JsonUtility.FromJson<T>(body);
                    return data != null ? ApiResult<T>.Ok(data) : ApiResult<T>.Fail("bad_response", "El servidor respondió en un formato inesperado.");
                }
                catch (ArgumentException)
                {
                    return ApiResult<T>.Fail("bad_response", "El servidor respondió en un formato inesperado.");
                }
            }

            // Error HTTP con mensaje del servidor (ya redactado para el estudiante).
            ErrorResponse error = null;
            try
            {
                error = JsonUtility.FromJson<ErrorResponse>(body);
            }
            catch (ArgumentException)
            {
                // Sin cuerpo JSON.
            }

            if (request.responseCode == 0 && request.error != null && request.error.Contains("timeout", StringComparison.OrdinalIgnoreCase))
            {
                return ApiResult<T>.Fail("timeout", "El servidor tardó demasiado en responder. Inténtalo de nuevo.");
            }

            return ApiResult<T>.Fail(error?.error ?? $"http_{request.responseCode}",
                !string.IsNullOrEmpty(error?.message) ? error.message : $"El servidor respondió con un error ({request.responseCode}).");
        }
    }

    public readonly struct ApiResult<T>
    {
        private ApiResult(T data, string errorCode, string errorMessage)
        {
            Data = data;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }

        public T Data { get; }
        public string ErrorCode { get; }
        public string ErrorMessage { get; }
        public bool Success => ErrorCode == null;

        public static ApiResult<T> Ok(T data) => new ApiResult<T>(data, null, null);
        public static ApiResult<T> Fail(string code, string message) => new ApiResult<T>(default, code, message);
    }

    [Serializable]
    public class HealthResponse
    {
        public bool ok;
        public bool geminiConfigured;
        public string model;
        public string message;
    }

    [Serializable]
    public class TranscriptionSegment
    {
        public float startSeconds;
        public float endSeconds;
        public string text;
    }

    [Serializable]
    public class TranscriptionResponse
    {
        public string model;
        public float audioSeconds;
        public bool speechDetected;
        public string language;
        public string transcript;
        public TranscriptionSegment[] segments;
    }

    [Serializable]
    public class ErrorResponse
    {
        public string error;
        public string message;
    }
}
