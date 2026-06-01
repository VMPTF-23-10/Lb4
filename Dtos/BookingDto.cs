namespace HotelBookingLab.Dtos;

public sealed record BookingDto(
    int Id,
    int RoomId,
    string RoomNumber,
    int HotelId,
    string HotelName,
    int ClientId,
    string ClientName,
    DateOnly CheckIn,
    DateOnly CheckOut,
    decimal TotalPrice,
    IReadOnlyCollection<BookingServiceDto> Services);

public sealed record BookingServiceDto(
    int Id,
    string Name,
    decimal Price);
