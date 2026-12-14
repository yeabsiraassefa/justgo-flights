namespace JustGo.Flights.CheckInBoarding.Models;

public class CheckInFlight
{
    public Guid Id { get; set; }

    public string? Gate { get; set; }

    public DateTimeOffset? DepartureUtc { get; set; }

    public CheckInStatus Status { get; set; }
        = CheckInStatus.Scheduled;
}
