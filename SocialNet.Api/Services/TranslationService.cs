using System.Text.Json;

namespace SocialNet.Api.Services
{
    public interface ITranslationService
    {
        Task<string> TranslateAsync(string text, string targetLang);
    }

    public class HttpTranslationService : ITranslationService
    {
        private readonly HttpClient _http;

        public HttpTranslationService(HttpClient http)
        {
            _http = http;
        }

        public async Task<string> TranslateAsync(string text, string targetLang)
        {
            try
            {
                // Використовуємо стабільний Google Translate API для невеликих запитів
                // sl=auto (автовизначення), tl=targetLang
                var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl={targetLang}&dt=t&q={Uri.EscapeDataString(text)}";

                var response = await _http.GetStringAsync(url);

                // Розбираємо складний JSON масив Google [[["переклад","оригінал"]...]]
                using var doc = JsonDocument.Parse(response);
                var result = doc.RootElement[0][0][0].GetString();

                return result ?? text;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Translation Error]: {ex.Message}");
                return text; // Повертаємо оригінал у разі збою
            }
        }
    }
}