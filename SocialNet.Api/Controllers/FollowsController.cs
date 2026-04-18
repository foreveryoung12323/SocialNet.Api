using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SocialNet.Api.Data;
using SocialNet.Api.Hubs;
using SocialNet.Api.Models;
using System.Security.Claims;

namespace SocialNet.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/follows")]
    public class FollowsController : ControllerBase
    {
        private readonly SocialNetDbContext _context;
        private readonly IHubContext<ChatHub> _hubContext;

        public FollowsController(SocialNetDbContext context, IHubContext<ChatHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // --- 1. ПІДПИСАТИСЯ ---
        [HttpPost("follow/{targetUserId}")]
        public async Task<IActionResult> Follow(int targetUserId)
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int currentUserId)) return Unauthorized();

            if (currentUserId == targetUserId) return BadRequest("Не можна підписатися на себе");

            var existing = await _context.Follows
                .FirstOrDefaultAsync(f => f.FollowerId == currentUserId && f.FollowingId == targetUserId);

            if (existing != null) return BadRequest("Вже підписані");

            var follow = new Follow { FollowerId = currentUserId, FollowingId = targetUserId };
            _context.Follows.Add(follow);

            // Створення об'єкта сповіщення
            var notification = new Notification
            {
                UserId = targetUserId,
                SenderId = currentUserId,
                Type = "Follow",
                Message = "підписався на вас",
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            // SIGNALR: Відправка миттєвого сповіщення
            var senderName = User.Identity?.Name ?? "Користувач";

            await _hubContext.Clients.User(targetUserId.ToString())
                .SendAsync("ReceiveNotification", new
                {
                    id = notification.Id,
                    type = notification.Type,
                    message = notification.Message,
                    senderName = senderName,
                    createdAt = notification.CreatedAt
                });

            return Ok();
        }

        // --- 2. ВІДПИСАТИСЯ ---
        [HttpPost("unfollow/{targetUserId}")]
        public async Task<IActionResult> Unfollow(int targetUserId)
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int currentUserId)) return Unauthorized();

            var follow = await _context.Follows
                .FirstOrDefaultAsync(f => f.FollowerId == currentUserId && f.FollowingId == targetUserId);

            if (follow == null) return BadRequest("Ви не підписані на цього користувача");

            _context.Follows.Remove(follow);
            await _context.SaveChangesAsync();
            return Ok();
        }

        // --- 3. СПИСОК ТИХ, НА КОГО Я ПІДПИСАНИЙ ---
        [HttpGet("following/{userId}")]
        public async Task<IActionResult> GetFollowing(int userId)
        {
            var following = await _context.Follows
                .Where(f => f.FollowerId == userId)
                .Include(f => f.Following)
                .Select(f => new { f.Following!.Id, f.Following.UserName, f.Following.AvatarUrl })
                .ToListAsync();
            return Ok(following);
        }

        // --- 4. СПИСОК МОЇХ ПІДПИСНИКІВ ---
        [HttpGet("followers/{userId}")]
        public async Task<IActionResult> GetFollowers(int userId)
        {
            var followers = await _context.Follows
                .Where(f => f.FollowingId == userId)
                .Include(f => f.Follower)
                .Select(f => new { f.Follower!.Id, f.Follower.UserName, f.Follower.AvatarUrl })
                .ToListAsync();
            return Ok(followers);
        }

        // --- 5. ПЕРЕВІРКА СТАТУСУ (ВИПРАВЛЕНО) ---
        [HttpGet("status/{targetUserId}")]
        public async Task<IActionResult> GetFollowStatus(int targetUserId)
        {
            // ТУТ БУЛА ПОМИЛКА, ЗАРАЗ ВИПРАВЛЕНО:
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int currentUserId))
                return Ok(new { isFollowing = false });

            var isFollowing = await _context.Follows
                .AnyAsync(f => f.FollowerId == currentUserId && f.FollowingId == targetUserId);

            return Ok(new { isFollowing });
        }
    }
}