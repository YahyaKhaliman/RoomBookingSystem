namespace RoomBooking.Core.Entities;

public class Room
{
    public int RoomId { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public string? Facilities { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
