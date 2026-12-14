using JustGo.Flights.GroundOperations.Models;
using Microsoft.EntityFrameworkCore;

namespace JustGo.Flights.GroundOperations.Data;

public class GroundOperationsDbContext : DbContext
{
    public GroundOperationsDbContext(
        DbContextOptions<GroundOperationsDbContext> options
    ) : base(options)
    {
    }

    public DbSet<GroundFlight> Flights => Set<GroundFlight>();
    public DbSet<TurnaroundTask> TurnaroundTasks =>
        Set<TurnaroundTask>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("groundoperations");

        // configures how the groundflight entity is represented in the database
        modelBuilder.Entity<GroundFlight>()
            .Property(f => f.Status)
            .HasConversion<string>();

        modelBuilder.Entity<TurnaroundTask>()
            .Property(t => t.Status)
            .HasConversion<string>();

        modelBuilder.Entity<GroundFlight>()
            .HasMany(f => f.Tasks)
            .WithOne(t => t.Flight)
            .HasForeignKey(t => t.FlightId);

        modelBuilder.Entity<TurnaroundTask>()
            .HasIndex(t => new { t.FlightId, t.Name })
            .IsUnique();
    }
}
  