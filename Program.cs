var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    application = "HotelBookingLab"
}))
.WithTags("System");

app.MapGet("/domain-summary", () => Results.Ok(new
{
    task = "Hotel booking system",
    entities = new[]
    {
        "Hotel",
        "Room",
        "Client",
        "Booking",
        "Service",
        "BookingService"
    },
    relations = new[]
    {
        "Hotel 1..N Room",
        "Room 1..N Booking",
        "Client 1..N Booking",
        "Booking N..M Service through BookingService"
    }
}))
.WithTags("System");

app.Run();
