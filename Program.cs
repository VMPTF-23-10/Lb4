using HotelBookingLab.Data;
using HotelBookingLab.Dtos;
using HotelBookingLab.Models;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HotelBookingContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        if (exception is BadHttpRequestException badRequest)
        {
            context.Response.StatusCode = badRequest.StatusCode;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Invalid request parameter.",
                details = badRequest.Message
            });
            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { error = "Unexpected server error." });
    });
});

app.UseSwagger();
app.UseSwaggerUI();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HotelBookingContext>();
    await db.Database.EnsureCreatedAsync();
    await SeedData.SeedAsync(db);
}

app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.MapGet("/hotels", async (HotelBookingContext db) =>
    await db.Hotels
        .AsNoTracking()
        .OrderBy(hotel => hotel.City)
        .ThenBy(hotel => hotel.Name)
        .Select(hotel => new
        {
            hotel.Id,
            hotel.Name,
            hotel.City,
            hotel.Address
        })
        .ToListAsync())
    .WithTags("Reference data");

app.MapGet("/clients", async (HotelBookingContext db) =>
    await db.Clients
        .AsNoTracking()
        .OrderBy(client => client.FullName)
        .Select(client => new
        {
            client.Id,
            client.FullName,
            client.Email,
            client.Phone
        })
        .ToListAsync())
    .WithTags("Reference data");

app.MapGet("/services", async (HotelBookingContext db) =>
    await db.Services
        .AsNoTracking()
        .OrderBy(service => service.Name)
        .Select(service => new
        {
            service.Id,
            service.Name,
            service.Price
        })
        .ToListAsync())
    .WithTags("Reference data");

app.MapGet("/rooms/available", async (
        HotelBookingContext db,
        DateOnly checkIn,
        DateOnly checkOut,
        int? hotelId,
        int? capacity) =>
    {
        if (checkIn >= checkOut)
        {
            return Results.BadRequest(new { error = "checkIn must be earlier than checkOut." });
        }

        var rooms = await db.Rooms
            .AsNoTracking()
            .Where(room => hotelId == null || room.HotelId == hotelId.Value)
            .Where(room => capacity == null || room.Capacity >= capacity.Value)
            .Where(room => !room.Bookings.Any(booking =>
                booking.CheckIn < checkOut && checkIn < booking.CheckOut))
            .OrderBy(room => room.Hotel.City)
            .ThenBy(room => room.Hotel.Name)
            .ThenBy(room => room.Number)
            .Select(room => new AvailableRoomDto(
                room.Id,
                room.HotelId,
                room.Hotel.Name,
                room.Hotel.City,
                room.Number,
                room.Type,
                room.Capacity,
                room.PricePerNight))
            .ToListAsync();

        return Results.Ok(rooms);
    })
    .WithTags("Rooms");

app.MapGet("/bookings", async (HotelBookingContext db) =>
    {
        var bookings = await db.Bookings
            .AsNoTracking()
            .Include(item => item.Client)
            .Include(item => item.Room)
                .ThenInclude(room => room.Hotel)
            .Include(item => item.BookingServices)
                .ThenInclude(item => item.Service)
            .OrderBy(item => item.CheckIn)
            .ThenBy(item => item.Room.Hotel.Name)
            .ThenBy(item => item.Room.Number)
            .ToListAsync();

        return Results.Ok(bookings.Select(ToBookingDto).ToList());
    })
    .WithTags("Bookings");

app.MapGet("/bookings/{id:int}", async (int id, HotelBookingContext db) =>
    {
        var booking = await db.Bookings
            .AsNoTracking()
            .Include(item => item.Client)
            .Include(item => item.Room)
                .ThenInclude(room => room.Hotel)
            .Include(item => item.BookingServices)
                .ThenInclude(item => item.Service)
            .FirstOrDefaultAsync(item => item.Id == id);

        return booking is null
            ? Results.NotFound(new { error = $"Booking {id} was not found." })
            : Results.Ok(ToBookingDto(booking));
    })
    .WithTags("Bookings");

app.MapPost("/bookings", async (CreateBookingRequest request, HotelBookingContext db) =>
    {
        if (request.CheckIn >= request.CheckOut)
        {
            return Results.BadRequest(new { error = "checkIn must be earlier than checkOut." });
        }

        var room = await db.Rooms
            .Include(item => item.Hotel)
            .FirstOrDefaultAsync(item => item.Id == request.RoomId);

        if (room is null)
        {
            return Results.NotFound(new { error = $"Room {request.RoomId} was not found." });
        }

        var clientExists = await db.Clients.AnyAsync(item => item.Id == request.ClientId);
        if (!clientExists)
        {
            return Results.NotFound(new { error = $"Client {request.ClientId} was not found." });
        }

        var hasConflict = await db.Bookings.AnyAsync(booking =>
            booking.RoomId == request.RoomId &&
            booking.CheckIn < request.CheckOut &&
            request.CheckIn < booking.CheckOut);

        if (hasConflict)
        {
            return Results.Conflict(new { error = "The room already has a booking for the selected dates." });
        }

        var serviceIds = request.ServiceIds?.Distinct().ToArray() ?? Array.Empty<int>();
        var services = serviceIds.Length == 0
            ? new List<Service>()
            : await db.Services
                .Where(service => serviceIds.Contains(service.Id))
                .ToListAsync();

        var missingServiceIds = serviceIds.Except(services.Select(service => service.Id)).ToArray();
        if (missingServiceIds.Length > 0)
        {
            return Results.BadRequest(new { error = $"Services not found: {string.Join(", ", missingServiceIds)}." });
        }

        var nights = request.CheckOut.DayNumber - request.CheckIn.DayNumber;
        var booking = new Booking
        {
            RoomId = request.RoomId,
            ClientId = request.ClientId,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut,
            TotalPrice = nights * room.PricePerNight + services.Sum(service => service.Price),
            BookingServices = services
                .Select(service => new BookingService { ServiceId = service.Id })
                .ToList()
        };

        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var created = await db.Bookings
            .AsNoTracking()
            .Include(item => item.Client)
            .Include(item => item.Room)
                .ThenInclude(item => item.Hotel)
            .Include(item => item.BookingServices)
                .ThenInclude(item => item.Service)
            .SingleAsync(item => item.Id == booking.Id);

        return Results.Created($"/bookings/{booking.Id}", ToBookingDto(created));
    })
    .WithTags("Bookings");

app.MapDelete("/bookings/{id:int}", async (int id, HotelBookingContext db) =>
    {
        var booking = await db.Bookings
            .Include(item => item.BookingServices)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (booking is null)
        {
            return Results.NotFound(new { error = $"Booking {id} was not found." });
        }

        db.Bookings.Remove(booking);
        await db.SaveChangesAsync();

        return Results.NoContent();
    })
    .WithTags("Bookings");

app.Run();

static BookingDto ToBookingDto(Booking booking)
{
    return new BookingDto(
        booking.Id,
        booking.RoomId,
        booking.Room.Number,
        booking.Room.HotelId,
        booking.Room.Hotel.Name,
        booking.ClientId,
        booking.Client.FullName,
        booking.CheckIn,
        booking.CheckOut,
        booking.TotalPrice,
        booking.BookingServices
            .Select(item => new BookingServiceDto(
                item.ServiceId,
                item.Service.Name,
                item.Service.Price))
            .OrderBy(item => item.Name)
            .ToArray());
}
