using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /api/v1/dashboard/summary
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var now = DateTime.Now;
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1);

        // 1. Ambil data semua booking berstatus Approved
        var approvedBookings = await _context.Bookings
            .Include(b => b.Room)
            .Include(b => b.Department)
            .Where(b => b.Status == "Approved")
            .ToListAsync();

        var totalBookings = await _context.Bookings.CountAsync();

        // Total Jam Pemakaian 
        var totalHours = approvedBookings.Sum(b => (b.EndTime - b.StartTime).TotalHours);

        // Ruangan Favorit
        var favoriteRoom = approvedBookings
            .GroupBy(b => b.Room.RoomName)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault() ?? "Belum Ada Data";

        // Departemen Teraktif
        var mostActiveDept = approvedBookings
            .GroupBy(b => b.Department.DepartmentName)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault() ?? "Belum Ada Data";

        // 2. Data Grafik Pemakaian per Departemen
        var deptUsage = await _context.Departments
            .Select(d => new
            {
                DepartmentName = d.DepartmentName,
                BookingCount = d.Bookings.Count(b => b.Status == "Approved")
            })
            .ToListAsync();

        // 3. Status Ruangan Hari Ini 
        var allRooms = await _context.Rooms.ToListAsync();
        var todayBookings = await _context.Bookings
            .Include(b => b.Room)
            .Where(b => b.Status == "Approved" && b.StartTime < todayEnd && b.EndTime > todayStart)
            .ToListAsync();

        var inUseRooms = new List<object>();
        var availableRooms = new List<object>();

        foreach (var room in allRooms)
        {
            // Cek apakah ruangan sedang dipakai saat jam sekarang
            var activeBooking = todayBookings.FirstOrDefault(b => b.RoomId == room.RoomId && b.StartTime <= now && b.EndTime >= now);

            if (activeBooking != null)
            {
                inUseRooms.Add(new
                {
                    RoomId = room.RoomId,
                    RoomName = room.RoomName,
                    TimeRange = $"{activeBooking.StartTime:HH:mm} - {activeBooking.EndTime:HH:mm}",
                    Status = "In Use"
                });
            }
            else
            {
                availableRooms.Add(new
                {
                    RoomId = room.RoomId,
                    RoomName = room.RoomName,
                    Status = "Available"
                });
            }
        }

        // Response Gabungan Lengkap
        var response = new
        {
            Kpi = new
            {
                TotalBooking = totalBookings,
                JamPemakaian = $"{Math.Round(totalHours, 1)} Jam",
                RuanganFavorit = favoriteRoom,
                DeptTeraktif = mostActiveDept
            },
            GrafikPerDepartemen = deptUsage,
            StatusRuanganHariIni = new
            {
                InUse = inUseRooms,
                Available = availableRooms
            }
        };

        return Ok(response);
    }
}
