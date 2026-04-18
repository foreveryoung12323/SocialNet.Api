using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNet.Api.Data;
using SocialNet.Api.Models;
using System.Security.Claims;

namespace SocialNet.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/notifications")]
    public class NotificationsController : ControllerBase
    {
        private readonly SocialNetDbContext _context;

        public NotificationsController(SocialNetDbContext context)
        {
            _context = context;
        }

        // --- 1. ОТРИМАТИ ВСІ МОЇ СПОВІЩЕННЯ ---
        [HttpGet]
        public async Task<IActionResult> GetMyNotifications()
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
                return Unauthorized();

            var notifications = await _context.Notifications
                .Include(n => n.Sender)
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new
                {
                    n.Id,
                    n.Type,
                    n.Message,
                    n.IsRead,
                    n.CreatedAt,
                    SenderName = n.Sender != null ? n.Sender.UserName : "Система",
                    SenderAvatar = n.Sender != null ? n.Sender.AvatarUrl : null
                })
                .ToListAsync();

            return Ok(notifications);
        }
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var count = await _context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
            return Ok(new { count });
        }

        // --- 2. ПОЗНАЧИТИ ЯК ПРОЧИТАНЕ ---
        [HttpPost("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var notification = await _context.Notifications.FindAsync(id);
            if (notification == null || notification.UserId != userId) return NotFound();

            notification.IsRead = true;
            await _context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // --- 3. ВИДАЛИТИ ВСІ СПОВІЩЕННЯ ---
        [HttpDelete("clear-all")]
        public async Task<IActionResult> ClearAll()
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var userNotifications = await _context.Notifications.Where(n => n.UserId == userId).ToListAsync();
            _context.Notifications.RemoveRange(userNotifications);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Сповіщення очищено" });
        }
    }
}