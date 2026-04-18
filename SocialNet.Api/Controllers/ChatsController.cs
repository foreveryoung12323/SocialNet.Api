using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNet.Api.Data;
using SocialNet.Api.Models;

namespace SocialNet.Api.Controllers
{
    [ApiController]
    [Route("api/chats")]
    [Authorize]
    public class ChatsController : ControllerBase
    {
        private readonly SocialNetDbContext _context;
        public ChatsController(SocialNetDbContext context) { _context = context; }
        private int MyId => int.Parse(User.FindFirst("id")?.Value ?? "0");

        [HttpPost("ping")]
        public async Task<IActionResult> Ping()
        {
            var user = await _context.Users.FindAsync(MyId);
            if (user != null) { user.LastSeen = DateTime.UtcNow; await _context.SaveChangesAsync(); }
            return Ok();
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .Where(u => u.Id != MyId)
                .Select(u => new { u.Id, u.UserName, u.AvatarUrl, u.IsBanned, u.LastSeen })
                .ToListAsync();
            return Ok(users);
        }

        [HttpPost("start/{targetId}")]
        public async Task<IActionResult> StartChat(int targetId)
        {
            var chatName = MyId < targetId ? $"{MyId}_{targetId}" : $"{targetId}_{MyId}";
            var chat = await _context.Chats.FirstOrDefaultAsync(c => c.Name == chatName);
            if (chat == null)
            {
                chat = new Chat { Name = chatName };
                _context.Chats.Add(chat);
                await _context.SaveChangesAsync();
            }
            return Ok(new { id = chat.Id, name = chat.Name });
        }

        [HttpGet("{chatId}/messages")]
        public async Task<IActionResult> GetMessages(int chatId)
        {
            var messages = await _context.Messages
                .Where(m => m.ChatId == chatId)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new { m.Id, m.ChatId, m.UserId, m.Text, m.CreatedAt, m.Transcript })
                .ToListAsync();
            return Ok(messages);
        }

        [HttpDelete("{chatId}")]
        public async Task<IActionResult> DeleteChat(int chatId)
        {
            var chat = await _context.Chats.FindAsync(chatId);
            if (chat == null) return NotFound();
            _context.Chats.Remove(chat);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("messages/{id}/transcript")]
        public async Task<IActionResult> SaveTranscript(int id, [FromBody] TranscriptDto req)
        {
            var msg = await _context.Messages.FindAsync(id);
            if (msg == null) return NotFound();
            msg.Transcript = req.Transcript;
            await _context.SaveChangesAsync();
            return Ok(new { text = msg.Text + $"[transcript]{req.Transcript}[/transcript]" });
        }
        public class TranscriptDto { public string Transcript { get; set; } = ""; }
    }
}