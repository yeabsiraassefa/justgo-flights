using JustGo.Flights.CheckInBoarding.Data;
using JustGo.Flights.CheckInBoarding.Models;
using JustGo.Flights.Contracts;
using Microsoft.EntityFrameworkCore;
using Rebus.Handlers;

namespace JustGo.Flights.CheckInBoarding.Handlers;

// Share helper: find the flight or create it if the event
// arrives before any other event for this flight
internal static class CheckInFlightHelper
{
    public static async Task<CheckInFlight> GetOrCreateAsync(
        CheckInDbContext db,
        Guid flightId)
    {
        var flight = await db.Flights
            .FirstOrDefaultAsync(f => f.Id == flightId);

        if (flight != null)
            return flight;

        flight = new CheckInFlight
        {
            Id = flightId,
            Status = CheckInStatus.Scheduled
        };

        db.Flights.Add(flight);
        return flight;
    }
}

// 1. FLIGHT DELAYED
public class FlightDelayedHandler : IHandleMessages<FlightDelayed>
{
    private readonly CheckInDbContext _db;
    private readonly ILogger<FlightDelayedHandler> _logger;

    public FlightDelayedHandler(
        CheckInDbContext db,
        ILogger<FlightDelayedHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(FlightDelayed message)
    {
        var flight = await CheckInFlightHelper.GetOrCreateAsync(
            _db, message.FlightId);

        if (flight.Status != CheckInStatus.Cancelled &&
            flight.Status != CheckInStatus.Closed &&
            (!flight.DepartureUtc.HasValue ||
             message.NewDepartureTime > flight.DepartureUtc.Value))
        {
            flight.DepartureUtc = message.NewDepartureTime;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "FlightDelayed processed for {FlightId}",
            message.FlightId);
    }
}

// 2. CHECK-IN OPENED
public class CheckInOpenedHandler : IHandleMessages<CheckInOpened>
{
    private readonly CheckInDbContext _db;
    private readonly ILogger<CheckInOpenedHandler> _logger;

    public CheckInOpenedHandler(
        CheckInDbContext db,
        ILogger<CheckInOpenedHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(CheckInOpened message)
    {
        var flight = await CheckInFlightHelper.GetOrCreateAsync(
            _db, message.FlightId);

        if (flight.Status == CheckInStatus.Scheduled)
        {
            flight.Status = CheckInStatus.CheckInOpen;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "CheckInOpened processed for {FlightId}, status {Status}",
            message.FlightId, flight.Status);
    }
}

// 3. BOARDING STARTED
public class BoardingStartedHandler : IHandleMessages<BoardingStarted>
{
    private readonly CheckInDbContext _db;
    private readonly ILogger<BoardingStartedHandler> _logger;

    public BoardingStartedHandler(
        CheckInDbContext db,
        ILogger<BoardingStartedHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(BoardingStarted message)
    {
        var flight = await CheckInFlightHelper.GetOrCreateAsync(
            _db, message.FlightId);

        if (flight.Status == CheckInStatus.Scheduled ||
            flight.Status == CheckInStatus.CheckInOpen)
        {
            flight.Status = CheckInStatus.Boarding;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "BoardingStarted processed for {FlightId}, status {Status}",
            message.FlightId, flight.Status);
    }
}

// 4. FLIGHT DEPARTED
public class FlightDepartedHandler : IHandleMessages<FlightDeparted>
{
    private readonly CheckInDbContext _db;
    private readonly ILogger<FlightDepartedHandler> _logger;

    public FlightDepartedHandler(
        CheckInDbContext db,
        ILogger<FlightDepartedHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(FlightDeparted message)
    {
        var flight = await CheckInFlightHelper.GetOrCreateAsync(
            _db, message.FlightId);

        if (flight.Status != CheckInStatus.Cancelled)
        {
            flight.Status = CheckInStatus.Closed;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "FlightDeparted processed for {FlightId}, status {Status}",
            message.FlightId, flight.Status);
    }
}

// 5. FLIGHT CANCELLED
public class FlightCancelledHandler : IHandleMessages<FlightCancelled>
{
    private readonly CheckInDbContext _db;
    private readonly ILogger<FlightCancelledHandler> _logger;

    public FlightCancelledHandler(
        CheckInDbContext db,
        ILogger<FlightCancelledHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(FlightCancelled message)
    {
        var flight = await CheckInFlightHelper.GetOrCreateAsync(
            _db, message.FlightId);

        if (flight.Status != CheckInStatus.Closed)
        {
            flight.Status = CheckInStatus.Cancelled;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "FlightCancelled processed for {FlightId}, status {Status}",
            message.FlightId, flight.Status);
    }
}
