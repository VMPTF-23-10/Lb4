using HotelBookingLab.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingLab.Data;

public sealed class HotelBookingContext(DbContextOptions<HotelBookingContext> options) : DbContext(options)
{
    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<BookingService> BookingServices => Set<BookingService>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Hotel>(entity =>
        {
            entity.Property(h => h.Name).HasMaxLength(120).IsRequired();
            entity.Property(h => h.City).HasMaxLength(80).IsRequired();
            entity.Property(h => h.Address).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.Property(r => r.Number).HasMaxLength(20).IsRequired();
            entity.Property(r => r.Type).HasMaxLength(60).IsRequired();
            entity.Property(r => r.PricePerNight).HasColumnType("decimal(10,2)");
            entity.HasIndex(r => new { r.HotelId, r.Number }).IsUnique();
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Rooms_Capacity_Positive", "\"Capacity\" > 0");
                t.HasCheckConstraint("CK_Rooms_Price_NonNegative", "\"PricePerNight\" >= 0");
            });

            entity.HasOne(r => r.Hotel)
                .WithMany(h => h.Rooms)
                .HasForeignKey(r => r.HotelId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Client>(entity =>
        {
            entity.Property(c => c.FullName).HasMaxLength(120).IsRequired();
            entity.Property(c => c.Email).HasMaxLength(160).IsRequired();
            entity.Property(c => c.Phone).HasMaxLength(40).IsRequired();
            entity.HasIndex(c => c.Email).IsUnique();
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Name).HasMaxLength(120).IsRequired();
            entity.Property(s => s.Price).HasColumnType("decimal(10,2)");
            entity.HasIndex(s => s.Name).IsUnique();
            entity.ToTable(t => t.HasCheckConstraint("CK_Services_Price_NonNegative", "\"Price\" >= 0"));
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(b => b.TotalPrice).HasColumnType("decimal(10,2)");
            entity.HasIndex(b => new { b.RoomId, b.CheckIn, b.CheckOut });
            entity.ToTable(t => t.HasCheckConstraint("CK_Bookings_CheckIn_Before_CheckOut", "\"CheckIn\" < \"CheckOut\""));

            entity.HasOne(b => b.Client)
                .WithMany(c => c.Bookings)
                .HasForeignKey(b => b.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BookingService>(entity =>
        {
            entity.HasKey(bs => new { bs.BookingId, bs.ServiceId });

            entity.HasOne(bs => bs.Booking)
                .WithMany(b => b.BookingServices)
                .HasForeignKey(bs => bs.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(bs => bs.Service)
                .WithMany(s => s.BookingServices)
                .HasForeignKey(bs => bs.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
