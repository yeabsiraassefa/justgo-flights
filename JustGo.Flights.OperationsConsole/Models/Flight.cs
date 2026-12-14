namespace JustGo.Flights.OperationsConsole.Models;

// Flight entity is what we store in the database
public class Flight {
    public Guid Id { get; set; }

    public string FlightNumber { get; set; } = string.Empty;

    public string Origin { get; set; } = string.Empty;

    public string Destination { get; set; } = string.Empty;

    public DateTimeOffset DepartureUtc { get; set; }

    public string? Gate { get; set; }

    public FlightStatus Status { get; set; } = FlightStatus.Scheduled;
}