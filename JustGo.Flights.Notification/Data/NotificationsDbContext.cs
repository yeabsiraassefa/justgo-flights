
using JustGo.Flights.Notifications.Models;
using Microsoft.EntityFrameworkCore;

namespace JustGo.Flights.Notifications.Data;

public class NotificationsDbContext : DbContext
{
    public NotificationsDbContext(
        DbContextOptions<NotificationsDbContext> options)
        : base(options)
    {
    }

    public DbSet<FlightNotification> Notifications =>
        Set<FlightNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("notifications");

        modelBuilder.Entity<FlightNotification>()
            .Property(n => n.Type)
            .HasConversion<string>();

        // One delay notice per flight and new departure time.
        modelBuilder.Entity<FlightNotification>()
            .HasIndex(n => new
            {
                n.FlightId,
                n.NewDepartureUtc
            })
            .IsUnique()
            .HasFilter("\"Type\" = 'Delayed'");

        // Only one cancellation notice per flight.
        modelBuilder.Entity<FlightNotification>()
            .HasIndex(n => n.FlightId)
            .IsUnique()
            .HasFilter("\"Type\" = 'Cancelled'");
    }
}
