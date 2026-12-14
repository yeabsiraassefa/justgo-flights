
using JustGo.Flights.BaggageHandling.Data;
using JustGo.Flights.BaggageHandling.Models;
using JustGo.Flights.Contracts;
using Microsoft.EntityFrameworkCore;
using Rebus.Handlers;

namespace JustGo.Flights.BaggageHandling.Handlers;

public class BaggageHandlingHandler :
    IHandleMessages<TurnaroundRescheduled>,
    IHandleMessages<BoardingStarted>,
    IHandleMessages<BoardingCompleted>,
    IHandleMessages<FlightCancelled>
{
    private readonly BaggageDbContext _db;
    private readonly ILogger<BaggageHandlingHandler> _logger;

    public BaggageHandlingHandler(
        BaggageDbContext db,
        ILogger<BaggageHandlingHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    private async Task<BaggageFlight> GetOrCreate(Guid flightId)
    {
        var flight = await _db.Flights
            .FirstOrDefaultAsync(f => f.Id == flightId);

        if (flight != null)
            return flight;

        flight = new BaggageFlight
        {
            Id = flightId,
            Status = BaggageStatus.Pending
        };

        _db.Flights.Add(flight);
        return flight;
    }

    // 1. Reschedule baggage loading
    public async Task Handle(TurnaroundRescheduled message)
    {
        var flight = await GetOrCreate(message.FlightId);

        // Only pending baggage can be rescheduled.
        // Ignore duplicate or older loading times.
        if (flight.Status == BaggageStatus.Pending &&
            (!flight.LoadingUtc.HasValue ||
             message.NewTurnaroundTime > flight.LoadingUtc.Value))
        {
            flight.LoadingUtc = message.NewTurnaroundTime;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "TurnaroundRescheduled: {FlightId}, loading time {LoadingTime}",
            flight.Id, flight.LoadingUtc);
    }

    // 2. Verify baggage when boarding starts
    public async Task Handle(BoardingStarted message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (flight.Status == BaggageStatus.Pending)
        {
            flight.Status = BaggageStatus.Verified;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "BoardingStarted: baggage {Status} for flight {FlightId}",
            flight.Status, flight.Id);
    }

    // 3. Finalize baggage after boarding completes
    public async Task Handle(BoardingCompleted message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (flight.Status != BaggageStatus.Offloaded &&
            flight.Status != BaggageStatus.Finalized)
        {
            flight.Status = BaggageStatus.Finalized;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "BoardingCompleted: baggage {Status} for flight {FlightId}",
            flight.Status, flight.Id);
    }

    // 4. Offload baggage when flight is cancelled
    public async Task Handle(FlightCancelled message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (flight.Status != BaggageStatus.Finalized &&
            flight.Status != BaggageStatus.Offloaded)
        {
            flight.Status = BaggageStatus.Offloaded;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "FlightCancelled: baggage {Status} for flight {FlightId}. Reason: {Reason}",
            flight.Status, flight.Id, message.Reason);
    }
}
