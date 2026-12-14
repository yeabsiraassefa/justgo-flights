
using JustGo.Flights.Contracts;
using JustGo.Flights.GroundOperations.Data;
using JustGo.Flights.GroundOperations.Models;
using Microsoft.EntityFrameworkCore;
using Rebus.Bus;
using Rebus.Handlers;

namespace JustGo.Flights.GroundOperations.Handlers;

public class GroundOperationsHandler :
    IHandleMessages<FlightScheduled>,
    IHandleMessages<GateAssigned>,
    IHandleMessages<FlightDelayed>,
    IHandleMessages<CheckInOpened>,
    IHandleMessages<BoardingStarted>,
    IHandleMessages<BoardingCompleted>,
    IHandleMessages<FlightDeparted>,
    IHandleMessages<FlightCancelled>
{
    private readonly GroundOperationsDbContext _db;
    private readonly IBus _bus;
    private readonly ILogger<GroundOperationsHandler> _logger;

    public GroundOperationsHandler(
        GroundOperationsDbContext db,
        IBus bus,
        ILogger<GroundOperationsHandler> logger)
    {
        _db = db;
        _bus = bus;
        _logger = logger;
    }

    private async Task<GroundFlight> GetOrCreate(Guid id)
    {
        var flight = await _db.Flights
            .Include(f => f.Tasks)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (flight != null)
            return flight;

        flight = new GroundFlight { Id = id };
        _db.Flights.Add(flight);
        return flight;
    }

    private static bool IsTerminal(GroundFlight flight)
    {
        return flight.Status is GroundFlightStatus.Cancelled
            or GroundFlightStatus.Departed;
    }

    private static void EnsureTasks(GroundFlight flight)
    {
        if (flight.DepartureUtc == null ||
            IsTerminal(flight) ||
            flight.Status == GroundFlightStatus.BoardingCompleted ||
            flight.Tasks.Count > 0)
            return;

        var departure = flight.DepartureUtc.Value;

        flight.Tasks.Add(new TurnaroundTask
        {
            FlightId = flight.Id,
            Name = "Fueling",
            ScheduledUtc = departure.AddMinutes(-60)
        });

        flight.Tasks.Add(new TurnaroundTask
        {
            FlightId = flight.Id,
            Name = "Catering",
            ScheduledUtc = departure.AddMinutes(-45)
        });

        flight.Tasks.Add(new TurnaroundTask
        {
            FlightId = flight.Id,
            Name = "Cleaning",
            ScheduledUtc = departure.AddMinutes(-30)
        });
    }

    // 1. Create the turnaround plan.
    public async Task Handle(FlightScheduled message)
    {
        var flight = await GetOrCreate(message.FlightId);

        flight.FlightNumber ??= message.FlightNumber;
        flight.Origin ??= message.Origin;
        flight.Destination ??= message.Destination;

        // Don't replace a newer departure received earlier.
        flight.DepartureUtc ??= message.DepartureTime;

        EnsureTasks(flight);
        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "FlightScheduled: {FlightId}, tasks {Count}",
            flight.Id, flight.Tasks.Count);
    }

    // 2. Update the gate while the flight is active.
    public async Task Handle(GateAssigned message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (!IsTerminal(flight) &&
            flight.Status != GroundFlightStatus.BoardingCompleted)
        {
            flight.Gate = message.Gate;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "GateAssigned: {FlightId}, gate {Gate}",
            flight.Id, flight.Gate);
    }

    // 3. Move pending tasks when departure is delayed.
    public async Task Handle(FlightDelayed message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (IsTerminal(flight) ||
            flight.Status == GroundFlightStatus.BoardingCompleted)
        {
            _logger.LogInformation(
                "Ignored delay for finished flight {FlightId}",
                flight.Id);
            return;
        }

        // Don't undo a newer delay with an older message.
        if (flight.DepartureUtc.HasValue &&
            message.NewDepartureTime <= flight.DepartureUtc.Value)
        {
            _logger.LogInformation(
                "Duplicate or older delay ignored for {FlightId}",
                flight.Id);
            return;
        }

        flight.DepartureUtc = message.NewDepartureTime;
        EnsureTasks(flight);

        foreach (var task in flight.Tasks.Where(
            t => t.Status == TurnaroundTaskStatus.Pending))
        {
            var minutesBeforeDeparture = task.Name switch
            {
                "Fueling" => 60,
                "Catering" => 45,
                "Cleaning" => 30,
                _ => 0
            };

            task.ScheduledUtc =
                message.NewDepartureTime.AddMinutes(-minutesBeforeDeparture);
        }

        await _db.SaveChangesAsync();

        var earliest = flight.Tasks
            .Where(t => t.Status == TurnaroundTaskStatus.Pending)
            .OrderBy(t => t.ScheduledUtc)
            .FirstOrDefault();

        if (earliest != null)
        {
            await _bus.Publish(new TurnaroundRescheduled(
                flight.Id, earliest.ScheduledUtc));
        }

        _logger.LogInformation(
            "FlightDelayed: {FlightId}, new departure {Departure}",
            flight.Id, flight.DepartureUtc);
    }

    // 4. Allow the crew to access the aircraft.
    public async Task Handle(CheckInOpened message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (flight.Status == GroundFlightStatus.Scheduled)
        {
            flight.Status = GroundFlightStatus.CheckInOpen;
            flight.CrewAccessOpen = true;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "CheckInOpened: {FlightId}, status {Status}",
            flight.Id, flight.Status);
    }

    // 5. Finalize turnaround when boarding starts.
    public async Task Handle(BoardingStarted message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (!IsTerminal(flight) &&
            flight.Status < GroundFlightStatus.Boarding)
        {
            flight.Status = GroundFlightStatus.Boarding;
            flight.CrewAccessOpen = true;

            foreach (var task in flight.Tasks.Where(
                t => t.Status == TurnaroundTaskStatus.Pending))
            {
                task.Status = TurnaroundTaskStatus.Completed;
            }
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "BoardingStarted: {FlightId}, turnaround finalized",
            flight.Id);
    }

    // 6. Complete boarding and release the gate.
    public async Task Handle(BoardingCompleted message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (!IsTerminal(flight) &&
            flight.Status < GroundFlightStatus.BoardingCompleted)
        {
            flight.Status = GroundFlightStatus.BoardingCompleted;
            flight.Gate = null;
            flight.CrewAccessOpen = false;

            foreach (var task in flight.Tasks.Where(
                t => t.Status == TurnaroundTaskStatus.Pending))
            {
                task.Status = TurnaroundTaskStatus.Completed;
            }
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "BoardingCompleted: {FlightId}, gate released",
            flight.Id);
    }

    // 7. Close ground operations after departure.
    public async Task Handle(FlightDeparted message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (flight.Status != GroundFlightStatus.Cancelled)
        {
            flight.Status = GroundFlightStatus.Departed;
            flight.Gate = null;
            flight.CrewAccessOpen = false;

            foreach (var task in flight.Tasks.Where(
                t => t.Status == TurnaroundTaskStatus.Pending))
            {
                task.Status = TurnaroundTaskStatus.Completed;
            }
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "FlightDeparted: {FlightId}", flight.Id);
    }

    // 8. Cancel remaining work and release the gate.
    public async Task Handle(FlightCancelled message)
    {
        var flight = await GetOrCreate(message.FlightId);

        if (flight.Status != GroundFlightStatus.Departed &&
            flight.Status != GroundFlightStatus.BoardingCompleted)
        {
            flight.Status = GroundFlightStatus.Cancelled;
            flight.Gate = null;
            flight.CrewAccessOpen = false;

            foreach (var task in flight.Tasks.Where(
                t => t.Status == TurnaroundTaskStatus.Pending))
            {
                task.Status = TurnaroundTaskStatus.Cancelled;
            }
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "FlightCancelled: {FlightId}, reason {Reason}",
            flight.Id, message.Reason);
    }
}
