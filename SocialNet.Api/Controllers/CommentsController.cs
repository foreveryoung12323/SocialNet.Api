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
    [Route("api/comments")]
    public class CommentsController : ControllerBase
    {
        private readonly SocialNetDbContext _context;

        public CommentsController(SocialNetDbContext context)
        {
            _context = context;
        }

        // --- 1. ОТРИМАТИ КОМЕНТАРІ ДО ПОСТА ---
        [HttpGet("post/{postId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByPost(int postId)
        {
            var comments = await _context.Comments
                .Include(c => c.User)
                .Where(c => c.PostId == postId)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new
                {
                    c.Id,
                    c.Text,
                    c.CreatedAt,
                    c.UserId,
                    UserName = c.User != null ? c.User.UserName : "Анонім",
                    UserAvatar = c.User != null ? c.User.AvatarUrl : null
                })
                .ToListAsync();

            return Ok(comments);
        }

        // --- 2. ДОДАТИ КОМЕНТАР ---
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CommentCreateDto dto)
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            if (string.IsNullOrWhiteSpace(dto.Text)) return BadRequest("Текст порожній");

            var comment = new Comment
            {
                Text = dto.Text,
                PostId = dto.PostId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);
            return Ok(new
            {
                comment.Id,
                comment.Text,
                comment.CreatedAt,
                UserName = user?.UserName,
                UserAvatar = user?.AvatarUrl
            });
        }

        // --- 3. ВИДАЛИТИ КОМЕНТАР ---
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var comment = await _context.Comments.FindAsync(id);
            if (comment == null) return NotFound();

            // ПРАВА: Автор коментаря або Адмін
            bool isAdmin = (userEmail == "stepavoloshyn27@gmail.com" || userRole == "Admin");

            if (comment.UserId != userId && !isAdmin)
            {
                return StatusCode(403, "Немає прав на видалення.");
            }

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Коментар видалено" });
        }
    }

    // DTO для створення коментаря (щоб не було помилок Missing Class)
    public class CommentCreateDto
    {
        public int PostId { get; set; }
        public string Text { get; set; } = string.Empty;
    }
}