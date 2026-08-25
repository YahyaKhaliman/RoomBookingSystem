using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Api.Controllers;

public class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;
}

[ApiController]
[Route("api/v1/[controller]")] 
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AuthController(ApplicationDbContext context)
    {
        _context = context;
    }

    // POST: /api/v1/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Email wajib diisi." });
        }

        var normalizedEmail = request.Email.Trim().ToLower();

        // Cari user di database MySQL beserta info Departemennya
        var user = await _context.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null)
        {
            return NotFound(new { message = "Email tidak terdaftar dalam sistem." });
        }

        // Normalisasi role: Jika di database "Approver", kita samakan sebagai "Admin"
        var mappedRole = user.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || 
            user.Role.Equals("Approver", StringComparison.OrdinalIgnoreCase)
            ? "Admin" 
            : "User";

        return Ok(new
        {
            message = "Login berhasil!",
            user = new
            {
                userId = user.UserId,
                email = user.Email,
                role = mappedRole,
                departmentId = user.DepartmentId,
                departmentName = user.Department?.DepartmentName ?? "Umum"
            }
        });
    }

    // GET: /api/v1/auth/users
    [HttpGet("users")]
    public async Task<IActionResult> GetAvailableUsers()
    {
        var users = await _context.Users
            .Include(u => u.Department)
            .Select(u => new
            {
                u.UserId,
                u.Email,
                Role = (u.Role == "Admin" || u.Role == "Approver") ? "Admin" : "User",
                DepartmentName = u.Department.DepartmentName
            })
            .ToListAsync();

        return Ok(users);
    }
}
