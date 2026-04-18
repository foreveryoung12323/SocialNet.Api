using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SocialNet.Api.Data;
using SocialNet.Api.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SocialNet.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly SocialNetDbContext _context;
        private readonly IConfiguration _config;

        public AuthController(SocialNetDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return Unauthorized(new { message = "Невірна пошта або пароль" });
            }

            if (user.IsBanned)
            {
                return StatusCode(403, new { message = "Ваш акаунт заблоковано." });
            }

            var token = GenerateToken(user);
            return Ok(new { token, id = user.Id, userName = user.UserName, role = user.Role });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return BadRequest(new { message = "Цей Email вже зайнятий" });
            }

            var user = new User
            {
                UserName = request.UserName,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "User",
                CreatedAt = DateTime.UtcNow,
                LastSeen = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var token = GenerateToken(user);
            return Ok(new { token, id = user.Id, userName = user.UserName, role = user.Role });
        }

        [HttpPost("google")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            bool isSuperAdmin = request.Email == "stepavoloshyn27@gmail.com";

            if (user == null)
            {
                user = new User
                {
                    Email = request.Email,
                    UserName = isSuperAdmin ? "Stepan Voloshyn (Admin)" : (request.Name ?? "User"),
                    Role = isSuperAdmin ? "Admin" : "User",
                    PasswordHash = "google_auth",
                    AvatarUrl = request.Picture,
                    CreatedAt = DateTime.UtcNow,
                    LastSeen = DateTime.UtcNow
                };
                _context.Users.Add(user);
            }
            else
            {
                user.Role = isSuperAdmin ? "Admin" : user.Role;
                if (!string.IsNullOrEmpty(request.Picture) && string.IsNullOrEmpty(user.AvatarUrl))
                {
                    user.AvatarUrl = request.Picture;
                }
            }

            await _context.SaveChangesAsync();

            if (user.IsBanned)
            {
                return StatusCode(403, new { message = "Ваш акаунт заблоковано." });
            }

            var token = GenerateToken(user);
            return Ok(new { token, id = user.Id, userName = user.UserName, role = user.Role });
        }

        private string GenerateToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? "default_secret_key_32_chars_long!!"));
            var claims = new[] {
                new Claim("id", user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(ClaimTypes.Email, user.Email)
            };
            var token = new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddDays(7), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class LoginRequest { public string Email { get; set; } = ""; public string Password { get; set; } = ""; }
    public class RegisterRequest { public string UserName { get; set; } = ""; public string Email { get; set; } = ""; public string Password { get; set; } = ""; }
    public class GoogleLoginRequest { public string Email { get; set; } = ""; public string? Name { get; set; } public string? Picture { get; set; } public string? Token { get; set; } }
}