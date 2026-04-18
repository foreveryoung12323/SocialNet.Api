using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SocialNet.Api.Data;
using SocialNet.Api.Models;

namespace SocialNet.Api.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly SocialNetDbContext _context;
        public ChatHub(SocialNetDbContext context) { _context = context; }

        public async Task JoinChat(int chatId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, chatId.ToString());
        }

        public async Task SendMessage(int senderId, int chatId, string text)
        {
            var message = new Message
            {
                ChatId = chatId,
                UserId = senderId,
                Text = text,
                CreatedAt = DateTime.UtcNow
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            // Відправляємо всім учасникам кімнати (чату)
            await Clients.Group(chatId.ToString()).SendAsync("ReceiveMessage", chatId, senderId, text, message.CreatedAt, message.Id);
        }
    }
}