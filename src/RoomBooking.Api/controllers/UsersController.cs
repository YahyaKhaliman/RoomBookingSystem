using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Core.Entities;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Api.Controllers;

public class CreateUserDto
{
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public int DepartmentId { get; set; }
}

public class UpdateRoleDto
{
    public string Role { get; set; } = "User";
}

[ApiController]
[Route("api/v1/[controller]")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public UsersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _context.Users
            .Include(u => u.Department)
            .OrderBy(u => u.Email)
            .Select(u => new
            {
                u.UserId,
                u.Email,
                Role = (u.Role == "Admin" || u.Role == "Approver") ? "Admin" : "User",
                DepartmentId = u.DepartmentId,
                DepartmentName = u.Department.DepartmentName,
                u.CreatedAt
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments()
    {
        var departments = await _context.Departments
            .OrderBy(d => d.DepartmentName)
            .ToListAsync();

        return Ok(departments);
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Email wajib diisi." });
        }

        var normalizedEmail = request.Email.Trim().ToLower();

        var existingUser = await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
        if (existingUser)
        {
            return Conflict(new { message = "Email sudah terdaftar." });
        }

        var user = new User
        {
            Email = normalizedEmail,
            Role = request.Role,
            DepartmentId = request.DepartmentId,
            CreatedAt = DateTime.Now
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAllUsers), new { id = user.UserId }, user);
    }

    [HttpPut("{id:int}/role")]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleDto request)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound(new { message = "Pengguna tidak ditemukan." });
        }

        user.Role = request.Role;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Role berhasil diubah menjadi {request.Role}.", user });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound(new { message = "Pengguna tidak ditemukan." });
        }

        // Cek relasi Foreign Key dengan tabel Bookings
        var hasBookings = await _context.Bookings.AnyAsync(b => b.UserId == id);
        if (hasBookings)
        {
            return BadRequest(new { message = "Akun tidak dapat dihapus karena memiliki riwayat data reservasi di sistem." });
        }

        try
        {
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Pengguna berhasil dihapus." });
        }
        catch (DbUpdateException)
        {
            return BadRequest(new { message = "Akun tidak dapat dihapus karena masih terhubung dengan data reservasi atau data lain di database." });
        }
    }
}
