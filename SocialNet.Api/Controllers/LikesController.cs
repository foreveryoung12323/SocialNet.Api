using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNet.Api.Data;
using SocialNet.Api.Models;

namespace SocialNet.Api.Controllers
{
    [ApiController]
    [Route("api/likes")]
    [Authorize]
    public class LikesController : ControllerBase
    {
        private readonly SocialNetDbContext _context;
        public LikesController(SocialNetDbContext context) { _context = context; }

        [HttpPost("{postId}")]
        public async Task<IActionResult> ToggleLike(int postId)
        {
            var userId = int.Parse(User.FindFirst("id")?.Value ?? "0");
            var like = await _context.Likes.FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == userId);

            bool isLiked;
            if (like == null)
            {
                _context.Likes.Add(new Like { PostId = postId, UserId = userId });
                isLiked = true;
            }
            else
            {
                _context.Likes.Remove(like);
                isLiked = false;
            }
            await _context.SaveChangesAsync();
            return Ok(new { liked = isLiked });
        }
    }
}