namespace HotelBookingLab.Models;

public sealed class Booking
{
    public int Id { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public decimal TotalPrice { get; set; }

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    public ICollection<BookingService> BookingServices { get; set; } = new List<BookingService>();
}
