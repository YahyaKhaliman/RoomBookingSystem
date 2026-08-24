using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using RoomBooking.Core.DTOs;
using RoomBooking.Core.Entities;
using RoomBooking.Core.Enums;
using RoomBooking.Core.Interfaces;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly RoomBookingDbContext _context;

    public AuditService(RoomBookingDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(int? userId, string action, string details, string? ipAddress = null)
    {
        try
        {
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                Action = action,
                Details = details,
                IpAddress = ipAddress,
                Timestamp = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }
        catch { }
    }
}

public class AuthService : IAuthService
{
    private readonly RoomBookingDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IAuditService _auditService;

    public AuthService(RoomBookingDbContext context, IConfiguration configuration, IAuditService auditService)
    {
        _context = context;
        _configuration = configuration;
        _auditService = auditService;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username || u.Email == request.Username);
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Username atau kata sandi tidak valid.");
        }

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "SecretKeyForRoomBookingSystem2026!@#$%^&*()_+");
        var expiresAt = DateTime.UtcNow.AddHours(12);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.GivenName, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            }),
            Expires = expiresAt,
            Issuer = _configuration["Jwt:Issuer"] ?? "RoomBookingApi",
            Audience = _configuration["Jwt:Audience"] ?? "RoomBookingClients",
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        await _auditService.LogAsync(user.Id, "Login", $"Pengguna {user.Username} login.");

        return new AuthResponseDto
        {
            Token = tokenHandler.WriteToken(token),
            ExpiresAt = expiresAt,
            User = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                Department = user.Department,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role,
                CreatedAt = user.CreatedAt
            }
        };
    }

    public async Task<UserDto> RegisterAsync(RegisterRequestDto request)
    {
        var user = new User
        {
            Username = request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FullName = request.FullName,
            Email = request.Email,
            Department = request.Department,
            PhoneNumber = request.PhoneNumber,
            Role = request.Role,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            Department = user.Department,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null) return null;
        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            Department = user.Department,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<List<UserDto>> GetAllUsersAsync()
    {
        var users = await _context.Users.ToListAsync();
        return users.Select(u => new UserDto
        {
            Id = u.Id,
            Username = u.Username,
            FullName = u.FullName,
            Email = u.Email,
            Department = u.Department,
            Role = u.Role,
            CreatedAt = u.CreatedAt
        }).ToList();
    }
}

public class RoomService : IRoomService
{
    private readonly RoomBookingDbContext _context;

    public RoomService(RoomBookingDbContext context)
    {
        _context = context;
    }

    public async Task<List<RoomDto>> GetAllRoomsAsync(bool onlyActive = true)
    {
        var query = _context.Rooms
            .Include(r => r.RoomFacilities)
                .ThenInclude(rf => rf.Facility)
            .AsQueryable();

        if (onlyActive) query = query.Where(r => r.IsActive);

        var list = await query.ToListAsync();
        return list.Select(r => new RoomDto
        {
            Id = r.Id,
            Name = r.Name,
            Code = r.Code,
            Capacity = r.Capacity,
            Location = r.Location,
            Floor = r.Floor,
            Description = r.Description,
            ImageUrl = r.ImageUrl,
            IsActive = r.IsActive,
            CreatedAt = r.CreatedAt,
            Facilities = r.RoomFacilities.Select(rf => new FacilityDto
            {
                Id = rf.FacilityId,
                Name = rf.Facility.Name,
                Icon = rf.Facility.Icon,
                Quantity = rf.Quantity
            }).ToList()
        }).ToList();
    }

    public async Task<RoomDto?> GetRoomByIdAsync(int id)
    {
        var r = await _context.Rooms
            .Include(r => r.RoomFacilities)
                .ThenInclude(rf => rf.Facility)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (r == null) return null;
        return new RoomDto
        {
            Id = r.Id,
            Name = r.Name,
            Code = r.Code,
            Capacity = r.Capacity,
            Location = r.Location,
            Floor = r.Floor,
            Description = r.Description,
            ImageUrl = r.ImageUrl,
            IsActive = r.IsActive,
            CreatedAt = r.CreatedAt,
            Facilities = r.RoomFacilities.Select(rf => new FacilityDto
            {
                Id = rf.FacilityId,
                Name = rf.Facility.Name,
                Icon = rf.Facility.Icon,
                Quantity = rf.Quantity
            }).ToList()
        };
    }

    public async Task<RoomDto> CreateRoomAsync(CreateRoomDto request)
    {
        var room = new Room
        {
            Name = request.Name,
            Code = request.Code,
            Capacity = request.Capacity,
            Location = request.Location,
            Floor = request.Floor,
            Description = request.Description,
            ImageUrl = request.ImageUrl,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        return (await GetRoomByIdAsync(room.Id))!;
    }

    public async Task<bool> DeleteRoomAsync(int id)
    {
        var room = await _context.Rooms.FindAsync(id);
        if (room == null) return false;
        room.IsActive = false;
        await _context.SaveChangesAsync();
        return true;
    }
}

public class BookingService : IBookingService
{
    private readonly RoomBookingDbContext _context;
    private readonly IAuditService _auditService;

    public BookingService(RoomBookingDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<List<BookingDto>> GetAllBookingsAsync(int? roomId = null, int? userId = null, DateTime? date = null, string? status = null)
    {
        var query = _context.Bookings
            .Include(b => b.Room)
            .Include(b => b.User)
            .AsQueryable();

        if (roomId.HasValue) query = query.Where(b => b.RoomId == roomId.Value);
        if (userId.HasValue) query = query.Where(b => b.UserId == userId.Value);

        if (date.HasValue)
        {
            var target = date.Value.Date;
            var next = target.AddDays(1);
            query = query.Where(b => b.StartTime < next && b.EndTime > target);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, true, out var st))
        {
            query = query.Where(b => b.Status == st);
        }

        var list = await query.OrderByDescending(b => b.StartTime).ToListAsync();
        return list.Select(MapToDto).ToList();
    }

    public async Task<BookingDto?> GetBookingByIdAsync(int id)
    {
        var b = await _context.Bookings
            .Include(b => b.Room)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == id);
        return b != null ? MapToDto(b) : null;
    }

    public async Task<AvailabilityResultDto> CheckAvailabilityAsync(CheckAvailabilityDto request)
    {
        if (request.StartTime >= request.EndTime)
        {
            return new AvailabilityResultDto { IsAvailable = false, Message = "Waktu mulai harus lebih awal dari waktu selesai." };
        }

        var conflicts = await _context.Bookings
            .Include(b => b.Room)
            .Include(b => b.User)
            .Where(b => b.RoomId == request.RoomId
                && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved)
                && (!request.ExcludeBookingId.HasValue || b.Id != request.ExcludeBookingId.Value)
                && b.StartTime < request.EndTime
                && b.EndTime > request.StartTime)
            .ToListAsync();

        if (conflicts.Count > 0)
        {
            return new AvailabilityResultDto
            {
                IsAvailable = false,
                Message = $"Jadwal bentrok dengan {conflicts.Count} reservasi lain.",
                ConflictingBookings = conflicts.Select(MapToDto).ToList()
            };
        }

        return new AvailabilityResultDto { IsAvailable = true, Message = "Ruangan tersedia." };
    }

    public async Task<BookingDto> CreateBookingAsync(int userId, CreateBookingDto request)
    {
        var avail = await CheckAvailabilityAsync(new CheckAvailabilityDto
        {
            RoomId = request.RoomId,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        });

        if (!avail.IsAvailable)
        {
            throw new InvalidOperationException(avail.Message);
        }

        var booking = new Booking
        {
            RoomId = request.RoomId,
            UserId = userId,
            Title = request.Title,
            Description = request.Description,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            AttendeesCount = request.AttendeesCount,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync(userId, "Create Booking", $"Pengajuan booking #{booking.Id}");
        return (await GetBookingByIdAsync(booking.Id))!;
    }

    public async Task<BookingDto> UpdateStatusAsync(int bookingId, int adminUserId, UpdateBookingStatusDto request)
    {
        var booking = await _context.Bookings.FindAsync(bookingId);
        if (booking == null) throw new KeyNotFoundException("Booking tidak ditemukan.");

        booking.Status = request.Status;
        booking.AdminNotes = request.AdminNotes;
        booking.RejectionReason = request.RejectionReason;
        booking.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync(adminUserId, "Update Booking Status", $"Booking #{booking.Id} status diubah ke {request.Status}");

        return (await GetBookingByIdAsync(booking.Id))!;
    }

    public async Task<bool> CancelBookingAsync(int bookingId, int userId, bool isAdmin = false)
    {
        var booking = await _context.Bookings.FindAsync(bookingId);
        if (booking == null) return false;

        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _auditService.LogAsync(userId, "Cancel Booking", $"Booking #{booking.Id} dibatalkan.");
        return true;
    }

    private static BookingDto MapToDto(Booking b)
    {
        return new BookingDto
        {
            Id = b.Id,
            RoomId = b.RoomId,
            RoomName = b.Room?.Name ?? "",
            RoomCode = b.Room?.Code ?? "",
            RoomLocation = b.Room?.Location ?? "",
            UserId = b.UserId,
            UserName = b.User?.Username ?? "",
            UserFullName = b.User?.FullName ?? "",
            UserEmail = b.User?.Email ?? "",
            Title = b.Title,
            Description = b.Description,
            StartTime = b.StartTime,
            EndTime = b.EndTime,
            AttendeesCount = b.AttendeesCount,
            Status = b.Status,
            RejectionReason = b.RejectionReason,
            AdminNotes = b.AdminNotes,
            CreatedAt = b.CreatedAt
        };
    }
}

public class DashboardService : IDashboardService
{
    private readonly RoomBookingDbContext _context;

    public DashboardService(RoomBookingDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        return new DashboardStatsDto
        {
            TotalRooms = await _context.Rooms.CountAsync(),
            ActiveRooms = await _context.Rooms.CountAsync(r => r.IsActive),
            TotalUsers = await _context.Users.CountAsync(),
            TotalBookingsToday = await _context.Bookings.CountAsync(b => b.StartTime < tomorrow && b.EndTime > today && b.Status != BookingStatus.Cancelled),
            PendingApprovals = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Pending),
            ApprovedBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Approved)
        };
    }
}
