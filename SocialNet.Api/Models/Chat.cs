namespace SocialNet.Api.Models
{
    public class Chat
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; // Зберігатиме ID_ID юзерів
        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}