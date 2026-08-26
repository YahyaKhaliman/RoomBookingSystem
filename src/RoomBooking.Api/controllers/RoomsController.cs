using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Core.Entities;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Api.Controllers;

public class CreateRoomDto
{
    public string RoomName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public string? Facilities { get; set; }
}

public class UpdateRoomDto
{
    public string RoomName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public string? Facilities { get; set; }
}

[ApiController]
[Route("api/v1/[controller]")]
public class RoomsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public RoomsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllRooms()
    {
        var rooms = await _context.Rooms
            .OrderBy(r => r.RoomName)
            .ToListAsync();

        return Ok(rooms);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetRoomById(int id)
    {
        var room = await _context.Rooms.FindAsync(id);
        if (room == null)
        {
            return NotFound(new { message = "Ruangan tidak ditemukan." });
        }

        return Ok(room);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomDto request)
    {
        if (string.IsNullOrWhiteSpace(request.RoomName))
        {
            return BadRequest(new { message = "Nama ruangan wajib diisi." });
        }

        if (request.Capacity <= 0)
        {
            return BadRequest(new { message = "Kapasitas ruangan harus lebih dari 0." });
        }

        var isExist = await _context.Rooms.AnyAsync(r => r.RoomName.ToLower() == request.RoomName.Trim().ToLower());
        if (isExist)
        {
            return Conflict(new { message = $"Ruangan dengan nama '{request.RoomName}' sudah ada." });
        }

        var room = new Room
        {
            RoomName = request.RoomName.Trim(),
            Capacity = request.Capacity,
            Facilities = request.Facilities?.Trim()
        };

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetRoomById), new { id = room.RoomId }, room);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateRoom(int id, [FromBody] UpdateRoomDto request)
    {
        if (string.IsNullOrWhiteSpace(request.RoomName))
        {
            return BadRequest(new { message = "Nama ruangan wajib diisi." });
        }

        if (request.Capacity <= 0)
        {
            return BadRequest(new { message = "Kapasitas ruangan harus lebih dari 0." });
        }

        var room = await _context.Rooms.FindAsync(id);
        if (room == null)
        {
            return NotFound(new { message = "Ruangan tidak ditemukan." });
        }

        var isDuplicate = await _context.Rooms.AnyAsync(r => r.RoomId != id && r.RoomName.ToLower() == request.RoomName.Trim().ToLower());
        if (isDuplicate)
        {
            return Conflict(new { message = $"Nama ruangan '{request.RoomName}' sudah digunakan oleh ruangan lain." });
        }

        room.RoomName = request.RoomName.Trim();
        room.Capacity = request.Capacity;
        room.Facilities = request.Facilities?.Trim();

        await _context.SaveChangesAsync();

        return Ok(new { message = "Data ruangan berhasil diperbarui.", room });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteRoom(int id)
    {
        var room = await _context.Rooms.FindAsync(id);
        if (room == null)
        {
            return NotFound(new { message = "Ruangan tidak ditemukan." });
        }

        var hasBookings = await _context.Bookings.AnyAsync(b => b.RoomId == id && b.Status != "Cancelled" && b.Status != "Rejected");
        if (hasBookings)
        {
            return BadRequest(new { message = "Ruangan tidak dapat dihapus karena masih memiliki jadwal reservasi aktif/tertunda." });
        }

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Ruangan berhasil dihapus." });
    }
}
