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
    [Route("api/payments")]
    public class PaymentsController : ControllerBase
    {
        private readonly SocialNetDbContext _context;

        public PaymentsController(SocialNetDbContext context) 
        { 
            _context = context; 
        }

        // Юзер каже: "Я хочу купити преміум"
        [HttpPost("request")]
        public async Task<IActionResult> CreateRequest()
        {
            var userIdStr = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) 
            {
                return Unauthorized("Користувач не знайдений");
            }

            var request = new PaymentRequest
            {
                UserId = userId,
                Amount = 100, // Ціна в грн
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _context.PaymentRequests.Add(request);
            await _context.SaveChangesAsync();
            return Ok(new { requestId = request.Id });
        }

        // АДМІН ПІДТВЕРДЖУЄ (Коли побачив гроші на карті)
        [Authorize(Roles = "Admin")]
        [HttpPost("approve/{id}")]
        public async Task<IActionResult> Approve(int id)
        {
            var req = await _context.PaymentRequests.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == id);
            if (req == null) return NotFound("Запит не знайдено");

            req.Status = "Approved";
            if (req.User != null)
            {
                req.User.IsPremium = true;
                req.User.IsVerified = true;
                req.User.PremiumUntil = DateTime.UtcNow.AddMonths(1);
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Преміум успішно активовано!" });
        }

        // ПОЛУЧИТЬ СПИСОК ЗАЯВОК ДЛЯ АДМИНА
        [Authorize(Roles = "Admin")]
        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingRequests()
        {
            var requests = await _context.PaymentRequests
                .Include(p => p.User)
                .Where(p => p.Status == "Pending")
                .Select(p => new {
                    p.Id,
                    p.Amount,
                    p.CreatedAt,
                    UserId = p.UserId,
                    UserName = p.User.UserName,
                    UserEmail = p.User.Email
                })
                .ToListAsync();

            return Ok(requests);
        }
    }
}