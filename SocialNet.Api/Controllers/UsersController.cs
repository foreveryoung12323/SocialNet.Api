using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNet.Api.Data;
using System.Security.Claims;

namespace SocialNet.Api.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly SocialNetDbContext _context;

        public UsersController(SocialNetDbContext context)
        {
            _context = context;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            var userId = int.Parse(User.FindFirst("id")?.Value ?? "0");
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            if (user.IsBanned) return StatusCode(403, new { message = "Акаунт заблоковано" });

            return Ok(new
            {
                user.Id,
                user.UserName,
                user.Email,
                user.Role,
                user.Bio,
                user.AvatarUrl,
                user.CreatedAt,
                user.Warnings,
                user.IsPremium,   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                user.IsVerified   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
            });
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _context.Users
                .Select(u => new {
                    u.Id,
                    u.UserName,
                    u.Email,
                    u.Role,
                    u.IsBanned,
                    u.Warnings,
                    u.IsPremium,  // <--- ДОДАНО ДЛЯ ПРЕМІУМУ (щоб в адмінці показувало галочки)
                    u.IsVerified  // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                })
                .ToListAsync();
            return Ok(users);
        }

        [HttpPost("{id}/ban")]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> ToggleBan(int id, [FromBody] bool isBanned)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            if (user.Email == "stepavoloshyn27@gmail.com") return BadRequest("Cannot ban superadmin");

            user.IsBanned = isBanned;
            await _context.SaveChangesAsync();
            return Ok(new { isBanned = user.IsBanned });
        }

        [HttpPost("{id}/warn")]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> WarnUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            if (user.Email == "stepavoloshyn27@gmail.com") return BadRequest("Cannot warn superadmin");

            user.Warnings += 1;
            if (user.Warnings >= 3)
            {
                user.IsBanned = true;
            }
            await _context.SaveChangesAsync();
            return Ok(new { warnings = user.Warnings, isBanned = user.IsBanned });
        }

        [HttpPost("{id}/promote")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PromoteUser(int id, [FromBody] string role)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            if (user.Email == "stepavoloshyn27@gmail.com") return BadRequest("Cannot change superadmin role");

            user.Role = role.Replace("\"", "");
            await _context.SaveChangesAsync();
            return Ok(new { role = user.Role });
        }

        [HttpPatch("update-profile")]
        public async Task<IActionResult> UpdateProfile([FromForm] string userName, [FromForm] string? bio, IFormFile? avatar)
        {
            var userId = int.Parse(User.FindFirst("id")?.Value ?? "0");
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            user.UserName = userName;
            user.Bio = bio;

            if (avatar != null)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(uploadsFolder);
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(avatar.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await avatar.CopyToAsync(stream);
                }
                user.AvatarUrl = "/uploads/" + fileName;
            }

            await _context.SaveChangesAsync();
            return Ok(new { user.UserName, user.Bio, user.AvatarUrl });
        }

        [HttpDelete("me")]
        public async Task<IActionResult> DeleteProfile()
        {
            var userId = int.Parse(User.FindFirst("id")?.Value ?? "0");
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _context.Users
                .Select(u => new {
                    u.Id,
                    u.UserName,
                    u.AvatarUrl,
                    u.Bio,
                    u.IsPremium,   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                    u.IsVerified   // <--- ДОДАНО ДЛЯ ПРЕМІУМУ
                })
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null) return NotFound();
            return Ok(user);
        }

        [HttpPost("buy-premium")]
        public async Task<IActionResult> BuyPremium()
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            user.IsPremium = true;
            user.IsVerified = true;
            user.ProfileColor = "#38bdf8";
            user.PremiumUntil = DateTime.UtcNow.AddMonths(1);

            await _context.SaveChangesAsync();
            return Ok(new { message = "Вітаємо! Тепер ви Premium користувач!" });
        }

        [HttpPost("{id}/remove-warn")]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> RemoveWarn(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound("Користувача не знайдено");

            if (user.Warnings > 0)
            {
                user.Warnings--;
                await _context.SaveChangesAsync();
            }

            return Ok(new { warnings = user.Warnings });
        }
    }
}