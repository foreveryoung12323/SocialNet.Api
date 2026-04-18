using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNet.Api.Data;
using SocialNet.Api.Models;
using SocialNet.Api.Services;
using System.Security.Claims;

namespace SocialNet.Api.Controllers
{
    [ApiController]
    [Route("api/posts")]
    [Authorize]
    public class PostsController : ControllerBase
    {
        private readonly SocialNetDbContext _context;
        public PostsController(SocialNetDbContext context) { _context = context; }

        private int MyId => int.Parse(User.FindFirst("id")?.Value ?? "0");

        [HttpGet]
        public async Task<IActionResult> GetFeed()
        {
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new {
                    p.Id,
                    p.Content,
                    p.ImageUrl,
                    p.CreatedAt,
                    p.UserId,
                    author = p.User!.UserName,
                    isPremium = p.User.IsPremium,   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                    isVerified = p.User.IsVerified, // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                    likesCount = p.Likes.Count,
                    isLiked = p.Likes.Any(l => l.UserId == MyId)
                }).ToListAsync();
            return Ok(posts);
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyPosts()
        {
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments)
                .Where(p => p.UserId == MyId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new {
                    p.Id,
                    p.Content,
                    p.ImageUrl,
                    p.CreatedAt,
                    p.UserId,
                    author = p.User!.UserName,
                    isPremium = p.User.IsPremium,   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                    isVerified = p.User.IsVerified, // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                    likesCount = p.Likes.Count,
                    isLiked = p.Likes.Any(l => l.UserId == MyId)
                }).ToListAsync();
            return Ok(posts);
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadPost([FromForm] IFormCollection formData)
        {
            var content = formData.TryGetValue("content", out var contentValue) ? contentValue.ToString() : "";
            var file = formData.Files.GetFile("file");

            string? imageUrl = null;
            if (file != null)
            {
                var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(folder);
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
                await file.CopyToAsync(stream);
                imageUrl = "/uploads/" + fileName;
            }

            var post = new Post { Content = content, ImageUrl = imageUrl, UserId = MyId, CreatedAt = DateTime.UtcNow };
            _context.Posts.Add(post);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePost(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return NotFound();

            var myRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            if (post.UserId != MyId && myRole != "Admin" && myRole != "Moderator") return StatusCode(403);

            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("{postId}/comments")]
        public async Task<IActionResult> GetComments(int postId)
        {
            var comments = await _context.Comments
                .Include(c => c.User)
                .Where(c => c.PostId == postId)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new {
                    c.Id,
                    c.Text,
                    c.CreatedAt,
                    c.UserId,
                    author = c.User!.UserName,
                    isPremium = c.User.IsPremium,   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ В КОМЕНТАРЯХ
                    isVerified = c.User.IsVerified  // <--- ДОДАНО ДЛЯ ПРЕМІУМУ В КОМЕНТАРЯХ
                })
                .ToListAsync();
            return Ok(comments);
        }

        [HttpPost("{postId}/comments")]
        public async Task<IActionResult> AddComment(int postId, [FromBody] CommentDto request)
        {
            var comment = new Comment { Text = request.Text, PostId = postId, UserId = MyId, CreatedAt = DateTime.UtcNow };
            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();
            var user = await _context.Users.FindAsync(MyId);
            return Ok(new { comment.Id, comment.Text, comment.CreatedAt, comment.UserId, author = user?.UserName, isPremium = user?.IsPremium, isVerified = user?.IsVerified });
        }

        [HttpDelete("comments/{id}")]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var comment = await _context.Comments.FindAsync(id);
            if (comment == null) return NotFound();

            var myRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            if (comment.UserId != MyId && myRole != "Admin" && myRole != "Moderator") return StatusCode(403);

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("upload-chat-media")]
        public async Task<IActionResult> UploadChatMedia(IFormFile file)
        {
            if (file == null) return BadRequest();
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            await file.CopyToAsync(stream);

            var ext = Path.GetExtension(file.FileName).ToLower();
            var type = ext is ".mp4" or ".webm" or ".mov" ? "video" : ext is ".mp3" or ".wav" or ".ogg" or ".m4a" ? "audio" : "image";

            return Ok(new { url = "/uploads/" + fileName, type });
        }

        [HttpGet("following")]
        public async Task<IActionResult> GetFollowingPosts()
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int currentUserId)) return Unauthorized();

            var followedUserIds = await _context.Follows
                .Where(f => f.FollowerId == currentUserId)
                .Select(f => f.FollowingId)
                .ToListAsync();

            if (!followedUserIds.Any()) return Ok(new List<object>());

            var posts = await _context.Posts
                .Where(p => followedUserIds.Contains(p.UserId))
                .Include(p => p.User)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new
                {
                    p.Id,
                    p.Content,
                    p.ImageUrl,
                    p.CreatedAt,
                    p.UserId, // Додав ID, він потрібен для Frontend'у
                    Author = p.User.UserName,
                    AuthorAvatar = p.User.AvatarUrl,
                    isPremium = p.User.IsPremium,   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                    isVerified = p.User.IsVerified  // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                })
                .ToListAsync();

            return Ok(posts);
        }

        [HttpPost("translate")]
        public async Task<IActionResult> Translate([FromBody] TranslateRequest request, [FromServices] ITranslationService translationService)
        {
            if (string.IsNullOrWhiteSpace(request.Text)) return BadRequest("Text is empty");
            var translatedText = await translationService.TranslateAsync(request.Text, request.TargetLang);
            return Ok(new { translatedText });
        }

        public class TranslateRequest
        {
            public string Text { get; set; } = "";
            public string TargetLang { get; set; } = "uk";
        }

        public class CommentDto { public string Text { get; set; } = ""; }
    }
}