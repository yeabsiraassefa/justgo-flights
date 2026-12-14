using JustGo.Flights.CheckInBoarding.Models;
// Allows us to use type defined like Dbcontext, DbContextoptions, Dbset, Modelbuilder
using Microsoft.EntityFrameworkCore;

namespace JustGo.Flights.CheckInBoarding.Data;

// Our class will inherit from EF core's DbContext
public class CheckInDbContext : DbContext {
    // This constructor receives a parameter named options, whose type is DbContextOptions<CheckInDbContext>.
    public CheckInDbContext(DbContextOptions<CheckInDbContext> options) : base(options)
    {

    }

    // EF core will map our CheckInFlight entity to a Flights table
    // DbSet<T> represents a collection of entities that EF Core can query and modify.
    public DbSet<CheckInFlight> Flights { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // put the tables managed by this DbContext inside the operationsconsole schema.
        modelBuilder.HasDefaultSchema("checkinboarding");

        modelBuilder.Entity<CheckInFlight>()
            .Property(f => f.Status)
            .HasConversion<string>();
    }
    
}