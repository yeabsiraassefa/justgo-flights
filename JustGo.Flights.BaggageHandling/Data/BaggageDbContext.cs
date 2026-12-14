
using JustGo.Flights.BaggageHandling.Models;
using Microsoft.EntityFrameworkCore;

namespace JustGo.Flights.BaggageHandling.Data;

public class BaggageDbContext : DbContext
{
    public BaggageDbContext(
        DbContextOptions<BaggageDbContext> options)
        : base(options)
    {
    }

    public DbSet<BaggageFlight> Flights =>
        Set<BaggageFlight>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("baggagehandling");

        modelBuilder.Entity<BaggageFlight>()
            .HasKey(f => f.Id);

        modelBuilder.Entity<BaggageFlight>()
            .Property(f => f.Status)
            .HasConversion<string>();
    }
}
