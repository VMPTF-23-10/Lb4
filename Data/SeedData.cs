using HotelBookingLab.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingLab.Data;

public static class SeedData
{
    public static async Task SeedAsync(HotelBookingContext db)
    {
        if (await db.Hotels.AnyAsync())
        {
            return;
        }

        var hotels = new[]
        {
            new Hotel
            {
                Name = "Dnipro Central Hotel",
                City = "Dnipro",
                Address = "Central Avenue 10",
                Rooms =
                {
                    new Room { Number = "101", Type = "Standard", Capacity = 2, PricePerNight = 1500m },
                    new Room { Number = "102", Type = "Standard", Capacity = 2, PricePerNight = 1600m },
                    new Room { Number = "201", Type = "Suite", Capacity = 4, PricePerNight = 3200m }
                }
            },
            new Hotel
            {
                Name = "Kyiv Riverside",
                City = "Kyiv",
                Address = "River Street 5",
                Rooms =
                {
                    new Room { Number = "11", Type = "Economy", Capacity = 1, PricePerNight = 1100m },
                    new Room { Number = "12", Type = "Family", Capacity = 4, PricePerNight = 2800m }
                }
            }
        };

        var clients = new[]
        {
            new Client { FullName = "Olena Kovalenko", Email = "olena@example.com", Phone = "+380501112233" },
            new Client { FullName = "Andrii Shevchenko", Email = "andrii@example.com", Phone = "+380671234567" }
        };

        var services = new[]
        {
            new Service { Name = "Breakfast", Price = 300m },
            new Service { Name = "Airport transfer", Price = 900m },
            new Service { Name = "Spa access", Price = 700m }
        };

        await db.AddRangeAsync(hotels);
        await db.AddRangeAsync(clients);
        await db.AddRangeAsync(services);
        await db.SaveChangesAsync();

        var bookedRoom = hotels[0].Rooms.Single(room => room.Number == "101");
        var breakfast = services.Single(service => service.Name == "Breakfast");

        db.Bookings.Add(new Booking
        {
            ClientId = clients[0].Id,
            RoomId = bookedRoom.Id,
            CheckIn = new DateOnly(2026, 6, 10),
            CheckOut = new DateOnly(2026, 6, 14),
            TotalPrice = 4 * bookedRoom.PricePerNight + breakfast.Price,
            BookingServices =
            {
                new BookingService { ServiceId = breakfast.Id }
            }
        });

        await db.SaveChangesAsync();
    }
}
