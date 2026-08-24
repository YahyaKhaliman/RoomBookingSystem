using System.Net.Http.Headers;
using System.Net.Http.Json;
using RoomBooking.Core.DTOs;

namespace RoomBooking.Web.Services;

public class ApiClient
{
    private readonly HttpClient _httpClient;

    public ApiClient(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        var baseUrl = config["ApiBaseUrl"] ?? "http://localhost:5000/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    public void SetToken(string token)
    {
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginRequestDto request)
    {
        var res = await _httpClient.PostAsJsonAsync("auth/login", request);
        if (res.IsSuccessStatusCode)
        {
            return await res.Content.ReadFromJsonAsync<AuthResponseDto>();
        }
        return null;
    }

    public async Task<List<RoomDto>> GetRoomsAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<RoomDto>>("rooms") ?? new();
        }
        catch
        {
            return new();
        }
    }

    public async Task<List<BookingDto>> GetBookingsAsync(int? userId = null, string? status = null)
    {
        try
        {
            var url = "bookings?";
            if (userId.HasValue) url += $"userId={userId.Value}&";
            if (!string.IsNullOrEmpty(status)) url += $"status={status}&";
            return await _httpClient.GetFromJsonAsync<List<BookingDto>>(url) ?? new();
        }
        catch
        {
            return new();
        }
    }

    public async Task<DashboardStatsDto?> GetStatsAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<DashboardStatsDto>("dashboard/stats");
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> CreateBookingAsync(CreateBookingDto request)
    {
        var res = await _httpClient.PostAsJsonAsync("bookings", request);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> CancelBookingAsync(int id)
    {
        var res = await _httpClient.PostAsync($"bookings/{id}/cancel", null);
        return res.IsSuccessStatusCode;
    }
}
