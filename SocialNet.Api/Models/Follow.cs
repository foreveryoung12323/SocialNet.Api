using System.Text.Json.Serialization;

namespace SocialNet.Api.Models
{
    public class Follow
    {
        public int Id { get; set; }

        public int FollowerId { get; set; }
        [JsonIgnore]
        public User? Follower { get; set; }

        public int FollowingId { get; set; }
        [JsonIgnore]
        public User? Following { get; set; }
    }
}