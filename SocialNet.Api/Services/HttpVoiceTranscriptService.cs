using System.Net.Http.Headers;
using System.Text.Json;

namespace SocialNet.Api.Services
{
    public class VoiceTranscriptResult
    {
        public bool Success { get; set; }
        public string Transcript { get; set; } = "";
        public string ErrorMessage { get; set; } = "";
        public static VoiceTranscriptResult Ok(string t) => new() { Success = true, Transcript = t };
        public static VoiceTranscriptResult Fail(string m) => new() { Success = false, ErrorMessage = m };
    }

    public interface IVoiceTranscriptService
    {
        Task<VoiceTranscriptResult> TranscribeAsync(string path, string lang = "uk");
    }

    public class HttpVoiceTranscriptService : IVoiceTranscriptService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;

        public HttpVoiceTranscriptService(HttpClient http, IConfiguration config)
        {
            _http = http;
            _config = config;
            _http.DefaultRequestHeaders.Add("User-Agent", "SocialNetApp");
        }

        public async Task<VoiceTranscriptResult> TranscribeAsync(string path, string lang = "uk")
        {
            var token = _config["HuggingFace:Token"];
            if (string.IsNullOrEmpty(token)) return VoiceTranscriptResult.Fail("Токен HuggingFace відсутній у appsettings.json");

            try
            {
                if (!File.Exists(path)) return VoiceTranscriptResult.Fail($"Файл не знайдено: {path}");

                // МАГІЯ ТУТ: Визначаємо правильний Content-Type
                var ext = Path.GetExtension(path).ToLower();
                var mimeType = ext switch
                {
                    ".ogg" => "audio/ogg",
                    ".webm" => "audio/webm",
                    ".wav" => "audio/wav",
                    ".mp3" => "audio/mpeg",
                    ".m4a" => "audio/m4a",
                    _ => "audio/webm" // За замовчуванням webm
                };

                var bytes = await File.ReadAllBytesAsync(path);

                using var req = new HttpRequestMessage(HttpMethod.Post, "https://router.huggingface.co/hf-inference/models/openai/whisper-large-v3-turbo");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                req.Headers.Add("x-wait-for-model", "true");

                var content = new ByteArrayContent(bytes);

                // Встановлюємо правильний Mime Type
                content.Headers.ContentType = new MediaTypeHeaderValue(mimeType);
                req.Content = content;

                var res = await _http.SendAsync(req);
                var json = await res.Content.ReadAsStringAsync();

                Console.WriteLine($"[Whisper API Response]: {json}");

                if (!res.IsSuccessStatusCode)
                {
                    return VoiceTranscriptResult.Fail($"Помилка API HuggingFace: {res.StatusCode}. {json}");
                }

                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("text", out var textProp))
                {
                    return VoiceTranscriptResult.Ok(textProp.GetString() ?? "");
                }

                return VoiceTranscriptResult.Fail("У відповіді API немає поля 'text'.");
            }
            catch (Exception ex)
            {
                return VoiceTranscriptResult.Fail($"Внутрішня помилка: {ex.Message}");
            }
        }
    }
}