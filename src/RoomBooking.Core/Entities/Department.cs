namespace RoomBooking.Core.Entities;

public class Department
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
