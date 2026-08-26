using ClosedXML.Excel;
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

    /// <summary>
    /// Ekspor laporan data reservasi ke format Microsoft Excel (.xlsx) asli
    /// dengan Judul Merge & Center, ukuran kolom adaptif sesuai isian, dan tata letak profesional.
    /// </summary>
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

        // 2. Buat Dokumen Excel (.xlsx) dengan ClosedXML
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Laporan Booking");

        // Definisi Header Kolom
        string[] headers = 
        {
            "No", "Kode Booking", "Nama Ruangan", "Kapasitas", "Departemen", 
            "Pemohon (Email)", "Tanggal Sesi", "Jam Mulai", "Jam Selesai", 
            "Durasi (Jam)", "Status Reservasi", "Waktu Pengajuan"
        };
        int totalColumns = headers.Length;

        // ── 1. JUDUL LAPORAN (MERGE & CENTER) ──
        var culture = new System.Globalization.CultureInfo("id-ID");
        var monthName = new DateTime(targetYear, targetMonth, 1).ToString("MMMM yyyy", culture);

        var titleRange = worksheet.Range(1, 1, 1, totalColumns);
        titleRange.Merge();
        titleRange.Value = $"LAPORAN RESERVASI RUANGAN - {monthName.ToUpper()}";
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = 14;
        titleRange.Style.Font.FontColor = XLColor.FromArgb(0, 134, 126); // Primary Teal
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(1).Height = 32;

        // ── 2. SUBJUDUL / KETERANGAN PERIODE (MERGE & CENTER) ──
        var subtitleRange = worksheet.Range(2, 1, 2, totalColumns);
        subtitleRange.Merge();
        subtitleRange.Value = $"Periode: 01 {monthName} s/d {endDate.AddDays(-1):dd} {monthName} | Total: {bookings.Count} Transaksi Reservasi";
        subtitleRange.Style.Font.FontSize = 10;
        subtitleRange.Style.Font.Italic = true;
        subtitleRange.Style.Font.FontColor = XLColor.FromArgb(100, 116, 139); // Slate-500
        subtitleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        subtitleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(2).Height = 20;

        // Spasi baris kosong
        worksheet.Row(3).Height = 10;

        // ── 3. HEADER TABEL ──
        int headerRow = 4;
        worksheet.Row(headerRow).Height = 26;

        for (int col = 0; col < totalColumns; col++)
        {
            var cell = worksheet.Cell(headerRow, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontSize = 10.5;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(15, 23, 42); // Slate-900
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        // ── 4. ISI DATA RESERVASI ──
        int currentRow = 5;
        int rowNumber = 1;

        foreach (var item in bookings)
        {
            worksheet.Row(currentRow).Height = 22;

            var durationHours = Math.Round((item.EndTime - item.StartTime).TotalHours, 1);
            var bookingCode = !string.IsNullOrWhiteSpace(item.BookingCode) ? item.BookingCode : $"#BKG-{item.BookingId:D4}";

            // Kolom 1: No
            worksheet.Cell(currentRow, 1).Value = rowNumber++;
            worksheet.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Kolom 2: Kode Booking
            worksheet.Cell(currentRow, 2).Value = bookingCode;
            worksheet.Cell(currentRow, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(currentRow, 2).Style.Font.FontName = "Consolas";

            // Kolom 3: Nama Ruangan
            worksheet.Cell(currentRow, 3).Value = item.Room?.RoomName ?? "-";
            worksheet.Cell(currentRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            worksheet.Cell(currentRow, 3).Style.Font.Bold = true;

            // Kolom 4: Kapasitas
            worksheet.Cell(currentRow, 4).Value = $"{item.Room?.Capacity ?? 0} Orang";
            worksheet.Cell(currentRow, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Kolom 5: Departemen
            worksheet.Cell(currentRow, 5).Value = (item.Department?.DepartmentName ?? "-").ToUpper();
            worksheet.Cell(currentRow, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            // Kolom 6: Pemohon (Email)
            worksheet.Cell(currentRow, 6).Value = item.User?.Email ?? "-";
            worksheet.Cell(currentRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            // Kolom 7: Tanggal Sesi
            worksheet.Cell(currentRow, 7).Value = item.StartTime.ToString("dd/MM/yyyy");
            worksheet.Cell(currentRow, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Kolom 8: Jam Mulai
            worksheet.Cell(currentRow, 8).Value = item.StartTime.ToString("HH:mm") + " WIB";
            worksheet.Cell(currentRow, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Kolom 9: Jam Selesai
            worksheet.Cell(currentRow, 9).Value = item.EndTime.ToString("HH:mm") + " WIB";
            worksheet.Cell(currentRow, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Kolom 10: Durasi (Jam)
            worksheet.Cell(currentRow, 10).Value = durationHours;
            worksheet.Cell(currentRow, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Kolom 11: Status Reservasi (Pewarnaan Badge)
            var statusCell = worksheet.Cell(currentRow, 11);
            statusCell.Value = item.Status;
            statusCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            statusCell.Style.Font.Bold = true;

            if (item.Status == "Approved")
            {
                statusCell.Style.Font.FontColor = XLColor.FromArgb(4, 120, 87);
                statusCell.Style.Fill.BackgroundColor = XLColor.FromArgb(209, 250, 229); // Light Green
            }
            else if (item.Status == "Pending")
            {
                statusCell.Style.Font.FontColor = XLColor.FromArgb(180, 83, 9);
                statusCell.Style.Fill.BackgroundColor = XLColor.FromArgb(254, 243, 199); // Light Yellow
            }
            else
            {
                statusCell.Style.Font.FontColor = XLColor.FromArgb(185, 28, 28);
                statusCell.Style.Fill.BackgroundColor = XLColor.FromArgb(254, 226, 226); // Light Red
            }

            // Kolom 12: Waktu Pengajuan
            worksheet.Cell(currentRow, 12).Value = item.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            worksheet.Cell(currentRow, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            currentRow++;
        }

        int lastDataRow = Math.Max(currentRow - 1, headerRow);

        // ── 5. GARIS TABEL (BORDER) & ALIGNMENT VERTICAL ──
        var tableRange = worksheet.Range(headerRow, 1, lastDataRow, totalColumns);
        tableRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        tableRange.Style.Border.InsideBorderColor = XLColor.FromArgb(226, 232, 240); // Slate-200
        tableRange.Style.Border.OutsideBorderColor = XLColor.FromArgb(148, 163, 184); // Slate-400

        // ── 6. PENYESUAIAN UKURAN KOLOM DENGAN ISIANNYA (AUTO-FIT + EXTRA PADDING) ──
        // Lakukan penyesuaian lebar kolom berdasarkan konten di baris tabel
        worksheet.Columns().AdjustToContents(headerRow, lastDataRow);

        // Berikan ruang padding ekstra pada setiap kolom agar tidak mepet
        for (int col = 1; col <= totalColumns; col++)
        {
            var currentWidth = worksheet.Column(col).Width;
            worksheet.Column(col).Width = Math.Max(currentWidth + 4, 13);
        }

        // Khusus kolom tertentu agar terlihat proporsional
        worksheet.Column(1).Width = 8;  // No
        worksheet.Column(2).Width = 20; // Kode Booking
        worksheet.Column(3).Width = Math.Max(worksheet.Column(3).Width, 24); // Nama Ruangan
        worksheet.Column(6).Width = Math.Max(worksheet.Column(6).Width, 26); // Pemohon Email

        // ── 7. SIMPAN KE MEMORY STREAM & DOWNLOAD ──
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"Laporan_Booking_{targetYear}_{targetMonth:D2}.xlsx";
        const string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return File(content, contentType, fileName);
    }
}
