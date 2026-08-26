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

        // 3. Status Ruangan Hari Ini & Rincian Jadwal Approved
        var allRooms = await _context.Rooms.OrderBy(r => r.RoomName).ToListAsync();
        var todayBookings = await _context.Bookings
            .Include(b => b.Room)
            .Include(b => b.Department)
            .Include(b => b.User)
            .Where(b => b.Status == "Approved" && b.StartTime < todayEnd && b.EndTime > todayStart)
            .OrderBy(b => b.StartTime)
            .ToListAsync();

        var roomDetails = new List<object>();
        var inUseRooms = new List<object>();
        var availableRooms = new List<object>();

        foreach (var room in allRooms)
        {
            var roomBookings = todayBookings
                .Where(b => b.RoomId == room.RoomId)
                .OrderBy(b => b.StartTime)
                .Select(b => new
                {
                    b.BookingId,
                    b.BookingCode,
                    StartTime = b.StartTime.ToString("HH:mm"),
                    EndTime = b.EndTime.ToString("HH:mm"),
                    TimeRange = $"{b.StartTime:HH:mm} - {b.EndTime:HH:mm}",
                    DepartmentName = b.Department != null ? b.Department.DepartmentName.ToUpper() : "—",
                    UserEmail = b.User != null ? b.User.Email : "—",
                    IsActiveNow = b.StartTime <= now && b.EndTime >= now,
                    IsUpcoming = b.StartTime > now,
                    IsPast = b.EndTime < now
                })
                .ToList();

            var activeBooking = roomBookings.FirstOrDefault(b => b.IsActiveNow);
            var isCurrentlyInUse = activeBooking != null;

            var roomObj = new
            {
                RoomId = room.RoomId,
                RoomName = room.RoomName,
                Capacity = room.Capacity,
                IsCurrentlyInUse = isCurrentlyInUse,
                ActiveBooking = activeBooking,
                Schedules = roomBookings,
                TotalApprovedToday = roomBookings.Count
            };

            roomDetails.Add(roomObj);

            if (isCurrentlyInUse)
            {
                inUseRooms.Add(new
                {
                    RoomId = room.RoomId,
                    RoomName = room.RoomName,
                    TimeRange = activeBooking!.TimeRange,
                    DepartmentName = activeBooking.DepartmentName,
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
                Rooms = roomDetails,
                InUse = inUseRooms,
                Available = availableRooms
            }
        };

        return Ok(response);
    }
}
