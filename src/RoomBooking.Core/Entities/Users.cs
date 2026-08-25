namespace RoomBooking.Core.Entities;

public class User
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public int DepartmentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Department Department { get; set; } = null!;
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
