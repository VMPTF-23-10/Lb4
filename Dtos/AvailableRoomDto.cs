namespace HotelBookingLab.Dtos;

public sealed record AvailableRoomDto(
    int Id,
    int HotelId,
    string HotelName,
    string City,
    string Number,
    string Type,
    int Capacity,
    decimal PricePerNight);
