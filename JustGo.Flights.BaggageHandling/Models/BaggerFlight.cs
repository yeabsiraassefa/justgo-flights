
namespace JustGo.Flights.BaggageHandling.Models;

public enum BaggageStatus
{
    Pending,
    Verified,
    Finalized,
    Offloaded
}

public class BaggageFlight
{
    public Guid Id { get; set; }

    public DateTimeOffset? LoadingUtc { get; set; }

    public BaggageStatus Status { get; set; }
        = BaggageStatus.Pending;
}
