namespace JustGo.Flights.GroundOperations.Models;

public enum TurnaroundTaskStatus
{
    Pending,
    Completed,
    Cancelled
}

public class TurnaroundTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FlightId { get; set; }

    public GroundFlight Flight { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public DateTimeOffset ScheduledUtc { get; set; }

    public TurnaroundTaskStatus Status { get; set; }
        = TurnaroundTaskStatus.Pending;
}