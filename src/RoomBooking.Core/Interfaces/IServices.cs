using RoomBooking.Core.DTOs;

namespace RoomBooking.Core.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request);
    Task<UserDto> RegisterAsync(RegisterRequestDto request);
    Task<UserDto?> GetUserByIdAsync(int id);
    Task<List<UserDto>> GetAllUsersAsync();
}

public interface IRoomService
{
    Task<List<RoomDto>> GetAllRoomsAsync(bool onlyActive = true);
    Task<RoomDto?> GetRoomByIdAsync(int id);
    Task<RoomDto> CreateRoomAsync(CreateRoomDto request);
    Task<bool> DeleteRoomAsync(int id);
}

public interface IBookingService
{
    Task<List<BookingDto>> GetAllBookingsAsync(int? roomId = null, int? userId = null, DateTime? date = null, string? status = null);
    Task<BookingDto?> GetBookingByIdAsync(int id);
    Task<BookingDto> CreateBookingAsync(int userId, CreateBookingDto request);
    Task<BookingDto> UpdateStatusAsync(int bookingId, int adminUserId, UpdateBookingStatusDto request);
    Task<bool> CancelBookingAsync(int bookingId, int userId, bool isAdmin = false);
    Task<AvailabilityResultDto> CheckAvailabilityAsync(CheckAvailabilityDto request);
}

public interface IDashboardService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync();
}

public interface IAuditService
{
    Task LogAsync(int? userId, string action, string details, string? ipAddress = null);
}
