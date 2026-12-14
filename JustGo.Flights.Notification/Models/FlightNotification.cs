namespace JustGo.Flights.Notifications.Models;

public enum NotificationType
{
    Delayed,
    Cancelled
}

public class FlightNotification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FlightId { get; set; }

    public NotificationType Type { get; set; }

    public DateTimeOffset? NewDepartureUtc { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset CreatedUtc { get; set; }
        = DateTimeOffset.UtcNow;
}
