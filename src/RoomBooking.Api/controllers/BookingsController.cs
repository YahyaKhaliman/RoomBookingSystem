using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Core.Entities;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Api.Controllers;

public class CreateBookingDto
{
    public int RoomId { get; set; }
    public int UserId { get; set; }
    public int DepartmentId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}

public class UpdateStatusDto
{
    public string Status { get; set; } = "Approved";
}

[ApiController]
[Route("api/v1/[controller]")] 
public class BookingsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public BookingsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("calendar")]
    public async Task<IActionResult> GetMonthlyCalendar(
        [FromQuery] int? month,
        [FromQuery] int? year,
        [FromQuery] DateTime? start,
        [FromQuery] DateTime? end,
        [FromQuery] int? roomId,
        [FromQuery] string? status,
        [FromQuery] int? userId)
    {
        DateTime startDate;
        DateTime endDate;

        if (start.HasValue && end.HasValue)
        {
            startDate = start.Value;
            endDate = end.Value;
        }
        else
        {
            var targetYear = year ?? DateTime.Now.Year;
            var targetMonth = month ?? DateTime.Now.Month;
            // Gunakan buffer awal & akhir bulan agar FullCalendar grid lintas minggu tidak terpotong
            startDate = new DateTime(targetYear, targetMonth, 1).AddDays(-7);
            endDate = new DateTime(targetYear, targetMonth, 1).AddMonths(1).AddDays(7);
        }

        var query = _context.Bookings
            .Include(b => b.Room)
            .Include(b => b.User)
            .Include(b => b.Department)
            .Where(b => b.StartTime < endDate && b.EndTime >= startDate && b.Status != "Cancelled");

        if (roomId.HasValue && roomId.Value > 0)
        {
            query = query.Where(b => b.RoomId == roomId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
        {
            query = query.Where(b => b.Status == status);
        }

        if (userId.HasValue && userId.Value > 0)
        {
            query = query.Where(b => b.UserId == userId.Value);
        }

        var events = await query
            .OrderBy(b => b.StartTime)
            .Select(b => new
            {
                b.BookingId,
                b.BookingCode,
                b.StartTime,
                b.EndTime,
                b.Status,
                b.CreatedAt,
                Room = new
                {
                    b.Room.RoomId,
                    b.Room.RoomName,
                    b.Room.Capacity,
                    b.Room.Facilities
                },
                User = new
                {
                    b.User.UserId,
                    b.User.Email,
                    b.User.Role
                },
                Department = new
                {
                    b.Department.DepartmentId,
                    b.Department.DepartmentName
                }
            })
            .ToListAsync();

        return Ok(events);
    }

    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto request)
    {
        if (request.StartTime >= request.EndTime)
        {
            return BadRequest(new { message = "Waktu mulai harus lebih awal dari waktu selesai." });
        }

        var isConflict = await _context.Bookings
            .AnyAsync(b => b.RoomId == request.RoomId
                        && (b.Status == "Approved" || b.Status == "Pending")
                        && b.StartTime < request.EndTime
                        && b.EndTime > request.StartTime);

        if (isConflict)
        {
            return Conflict(new { message = "Jadwal bentrok! Ruangan sudah dipesan pada rentang jam tersebut." });
        }

        // Generate BookingCode Standar Industri: BKG-YYYYMM-XXXX (contoh: BKG-202608-0001)
        var countToday = await _context.Bookings.CountAsync() + 1;
        var bookingCode = $"BKG-{DateTime.Now:yyyyMM}-{countToday:D4}";

        var booking = new Booking
        {
            BookingCode = bookingCode,
            RoomId = request.RoomId,
            UserId = request.UserId,
            DepartmentId = request.DepartmentId,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Status = "Pending",
            CreatedAt = DateTime.Now
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetMonthlyCalendar), new { id = booking.BookingId }, booking);
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateBookingStatus(int id, [FromBody] UpdateStatusDto request)
    {
        var booking = await _context.Bookings.FindAsync(id);
        if (booking == null)
        {
            return NotFound(new { message = "Data reservasi tidak ditemukan." });
        }

        if (request.Status == "Approved")
        {
            var isConflict = await _context.Bookings
                .AnyAsync(b => b.RoomId == booking.RoomId
                            && b.BookingId != booking.BookingId
                            && b.Status == "Approved"
                            && b.StartTime < booking.EndTime
                            && b.EndTime > booking.StartTime);

            if (isConflict)
            {
                return Conflict(new { message = "Tidak dapat menyetujui. Sudah ada reservasi lain yang disetujui pada jam ini." });
            }
        }

        booking.Status = request.Status;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Status booking berhasil diubah menjadi {request.Status}.", booking });
    }
}
