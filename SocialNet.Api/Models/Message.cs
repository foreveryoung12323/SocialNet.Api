using System.Text.Json.Serialization;

namespace SocialNet.Api.Models
{
    public class Message
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? Transcript { get; set; }

        public int UserId { get; set; }
        [JsonIgnore]
        public User? User { get; set; }

        public int ChatId { get; set; }
        [JsonIgnore]
        public Chat? Chat { get; set; }
    }
}