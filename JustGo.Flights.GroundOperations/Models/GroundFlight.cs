namespace JustGo.Flights.GroundOperations.Models;

public enum GroundFlightStatus {
    Scheduled,
    CheckInOpen,
    Boarding,
    BoardingCompleted,
    Departed,
    Cancelled
}

public class GroundFlight 
{
    public Guid Id { get; set; }
    public string? FlightNumber { get; set; }
    public string? Origin { get; set; }
    public string? Destination { get; set; }
    public string? Gate { get; set; }
    public DateTimeOffset? DepartureUtc { get; set; }
    public GroundFlightStatus Status { get; set; }
        = GroundFlightStatus.Scheduled;

    public bool CrewAccessOpen { get; set; }

    public List<TurnaroundTask> Tasks { get; set; } = new();
}