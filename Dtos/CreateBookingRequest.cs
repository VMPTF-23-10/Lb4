namespace HotelBookingLab.Dtos;

public sealed record CreateBookingRequest(
    int RoomId,
    int ClientId,
    DateOnly CheckIn,
    DateOnly CheckOut,
    IReadOnlyCollection<int>? ServiceIds);
