using System.Text.Json.Serialization;

namespace SocialNet.Api.Models
{
    public class User
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        [JsonIgnore]
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = "User"; // User, Moderator, Admin
        public string? Bio { get; set; }
        public string? AvatarUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsBanned { get; set; } = false;
        public int Warnings { get; set; } = 0;
        public DateTime LastSeen { get; set; } = DateTime.UtcNow;

        // Навігаційні властивості
        [JsonIgnore]
        public ICollection<Post> Posts { get; set; } = new List<Post>();
        [JsonIgnore]
        public ICollection<Like> Likes { get; set; } = new List<Like>();
        [JsonIgnore]
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();

        public bool IsPremium { get; set; } = false;
        public bool IsVerified { get; set; } = false; // Синя галочка
        public string? ProfileColor { get; set; } // Кастомний колір для ніка
        public DateTime? PremiumUntil { get; set; } // Термін дії підписки
    }
}