using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")] 
public class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /api/v1/reports/export/excel (Stream Unduhan Laporan Spreadsheet / CSV)
    [HttpGet("export/excel")]
    public async Task<IActionResult> ExportToExcel([FromQuery] int? month, [FromQuery] int? year)
    {
        var targetYear = year ?? DateTime.Now.Year;
        var targetMonth = month ?? DateTime.Now.Month;

        var startDate = new DateTime(targetYear, targetMonth, 1);
        var endDate = startDate.AddMonths(1);

        // 1. Ambil data transaksi booking dari MySQL beserta relasinya
        var bookings = await _context.Bookings
            .Include(b => b.Room)
            .Include(b => b.User)
            .Include(b => b.Department)
            .Where(b => b.StartTime < endDate && b.EndTime >= startDate)
            .OrderBy(b => b.StartTime)
            .ToListAsync();

        // 2. Format Data ke bentuk CSV (Kompatibel langsung dibuka di Microsoft Excel)
        var csvBuilder = new StringBuilder();

        // Baris Header Kolom Excel
        csvBuilder.AppendLine("ID Booking,Nama Ruangan,Kapasitas,Departemen,Pemesan (Email),Waktu Mulai,Waktu Selesai,Durasi (Jam),Status");

        // Baris Isi Data
        foreach (var item in bookings)
        {
            var durationHours = Math.Round((item.EndTime - item.StartTime).TotalHours, 1);
            var roomName = item.Room?.RoomName.Replace(",", " ") ?? "-";
            var deptName = item.Department?.DepartmentName.Replace(",", " ") ?? "-";
            var userEmail = item.User?.Email ?? "-";

            csvBuilder.AppendLine($"{item.BookingId},{roomName},{item.Room?.Capacity},{deptName},{userEmail},{item.StartTime:yyyy-MM-dd HH:mm},{item.EndTime:yyyy-MM-dd HH:mm},{durationHours},{item.Status}");
        }

        // 3. Konversi ke Byte Array dengan Encoding UTF-8
        var bytes = Encoding.UTF8.GetBytes(csvBuilder.ToString());
        var fileName = $"Laporan_Booking_{targetYear}_{targetMonth:D2}.csv";

        // 4. Stream File ke Browser sebagai Unduhan (Memicu download file otomatis di client)
        return File(bytes, "text/csv", fileName);
    }
}
