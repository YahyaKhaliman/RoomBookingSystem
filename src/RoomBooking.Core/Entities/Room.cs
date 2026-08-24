namespace RoomBooking.Core.Entities;

public class Facility
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Description { get; set; }

    public ICollection<RoomFacility> RoomFacilities { get; set; } = new List<RoomFacility>();
}

public class RoomFacility
{
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    public int FacilityId { get; set; }
    public Facility Facility { get; set; } = null!;

    public int Quantity { get; set; } = 1;
}

public class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public string Location { get; set; } = string.Empty;
    public string? Floor { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RoomFacility> RoomFacilities { get; set; } = new List<RoomFacility>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
