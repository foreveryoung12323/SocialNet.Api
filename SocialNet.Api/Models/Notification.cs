using System.Text.Json.Serialization;

namespace SocialNet.Api.Models
{
    public class Notification
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        [JsonIgnore]
        public User? User { get; set; }

        public int? SenderId { get; set; }
        [JsonIgnore]
        public User? Sender { get; set; }

        public string Type { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}