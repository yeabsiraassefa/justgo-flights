using JustGo.Flights.OperationsConsole.Models;
using Microsoft.EntityFrameworkCore;

namespace JustGo.Flights.OperationsConsole.Data;

public class FlightsDbContext : DbContext {
    /* 
    public FlightsDbContext(...) — This is the constructor of our class.
    DbContextOptions<FlightsDbContext> — This is the type of configuration it expects(we pass this ocnfiguration in our program.cs)
    options — This is the parameter name.
    : base(options) — Pass that configuration to the parent class's constructor.
    */
    public FlightsDbContext(DbContextOptions<FlightsDbContext> options) : base(options) {

    }

    // C# representation of the Flights database table
    public DbSet<Flight> Flights { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        // put the tables managed by this DbContext inside the operationsconsole schema.
        modelBuilder.HasDefaultSchema("operationsconsole");

        // We build our model using flight entities 
        modelBuilder.Entity<Flight>()
            .Property(f => f.Status) // stores status first as int
            .HasConversion<string>(); // is then converted to be stores as string
    }
}