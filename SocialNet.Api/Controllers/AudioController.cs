using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialNet.Api.Services;

namespace SocialNet.Api.Controllers
{
    [ApiController]
    [Route("api/audio")]
    [Authorize]
    public class AudioController : ControllerBase
    {
        private readonly IVoiceTranscriptService _transcriptService;
        private readonly IWebHostEnvironment _env;

        public AudioController(IVoiceTranscriptService transcriptService, IWebHostEnvironment env)
        {
            _transcriptService = transcriptService;
            _env = env;
        }

        [HttpPost("transcribe")]
        public async Task<IActionResult> Transcribe([FromBody] TranscribeRequest request)
        {
            if (string.IsNullOrEmpty(request.MediaUrl)) return BadRequest("URL порожній");

            // Отримуємо чистий шлях /uploads/file.webm
            string relativePath = request.MediaUrl;
            if (relativePath.StartsWith("http"))
            {
                var uri = new Uri(relativePath);
                relativePath = uri.AbsolutePath;
            }

            // Виправляємо шлях для Windows
            relativePath = relativePath.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString());
            var filePath = Path.Combine(_env.WebRootPath, relativePath);

            Console.WriteLine($"[Transcribe] Шукаю файл за шляхом: {filePath}");

            var result = await _transcriptService.TranscribeAsync(filePath, request.Language);

            if (!result.Success)
            {
                Console.WriteLine($"[Transcribe Error]: {result.ErrorMessage}");
                return BadRequest(result.ErrorMessage);
            }

            return Ok(new { transcript = result.Transcript });
        }
    }

    public class TranscribeRequest
    {
        public string MediaUrl { get; set; } = "";
        public string Language { get; set; } = "uk";
    }
}