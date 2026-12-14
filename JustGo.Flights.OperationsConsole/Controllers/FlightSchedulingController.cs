using JustGo.Flights.OperationsConsole.Data;
using JustGo.Flights.OperationsConsole.DTOs;
using JustGo.Flights.OperationsConsole.Models;
using JustGo.Flights.Contracts;
using Rebus.Bus;
using Microsoft.AspNetCore.Mvc;

namespace JustGo.Flights.OperationsConsole.Controllers;

[ApiController] // this tells that the class is an api controller
[Route("[controller]")] // our base URL of our controller
public class FlightSchedulingController : ControllerBase {
    private readonly FlightsDbContext _db;
    // Ibus is interface provided by rebus
    private readonly IBus _bus;

    public FlightSchedulingController(FlightsDbContext db, IBus bus) {
        _db = db;
        _bus = bus;
    }

    [HttpPost]
    // [FromBody] CreateFlightRequest request = Read the HTTP request body and convert its JSON into a CreateFlightRequest object.
    public async Task<IActionResult> CreateFlight([FromBody] CreateFlightRequest request) {
        if (request.DepartureUtc.Offset != TimeSpan.Zero) {
            return BadRequest("Departure time must be in UTC.");
        }

        var flight = new Flight {
            Id = Guid.NewGuid(),// GUIDs are larger than integers e.g like Flight a8b4d179-...Flight c9f272d0-...
            FlightNumber = request.FlightNumber,
            Origin = request.Origin,
            Destination = request.Destination,
            DepartureUtc = request.DepartureUtc,
            Status = FlightStatus.Scheduled
        };

        _db.Flights.Add(flight);

        await _db.SaveChangesAsync();

        await _bus.Publish(new FlightScheduled(
            flight.Id,
            flight.FlightNumber,
            flight.Origin,
            flight.Destination,
            flight.DepartureUtc
        ));

        return Accepted(new {
            FlightId = flight.Id
        });

    }

    [HttpPost("{flightId:guid}/gate")]
    public async Task<IActionResult> AssignGate( Guid flightId, [FromBody] AssignGateRequest request) 
    {
        var flight = await _db.Flights.FindAsync(flightId);

        if (flight == null) 
        {
            return NotFound();
        }

        if (flight.Status == FlightStatus.Cancelled ||
            flight.Status == FlightStatus.Departed)
        {
            return Conflict("Cannot assign a gate to a cancelled or departed flight.");
        }

        if (flight.Gate == request.Gate)
        {
            return Ok();
        }

        flight.Gate = request.Gate;

        await _db.SaveChangesAsync();

        await _bus.Publish(new GateAssigned(
            flight.Id,
            flight.Gate
        ));

        return Accepted();
    }


    [HttpPost("{flightId:guid}/delay")]
    public async Task<IActionResult> DelayFlight(
        Guid flightId,
        [FromBody] DelayFlightRequest request)
    {
        var flight = await _db.Flights.FindAsync(flightId);

        if (flight == null)
            return NotFound();

        if (flight.Status == FlightStatus.Cancelled ||
            flight.Status == FlightStatus.Departed)
            return Conflict("Flight cannot be delayed.");

        if (request.NewDepartureUtc.Offset != TimeSpan.Zero)
            return BadRequest("Departure time must be UTC.");

        if (request.NewDepartureUtc < flight.DepartureUtc)
            return Conflict("Departure time cannot move backwards.");

        if (request.NewDepartureUtc == flight.DepartureUtc)
            return Ok();

        flight.DepartureUtc = request.NewDepartureUtc;

        await _db.SaveChangesAsync();

        await _bus.Publish(new FlightDelayed(
            flight.Id,
            flight.DepartureUtc,
            request.Reason
        ));

        return Accepted();
    }

    [HttpPost("{flightId:guid}/checkin/open")]
    public async Task<IActionResult> OpenCheckIn(Guid flightId)
    {
        var flight = await _db.Flights.FindAsync(flightId);

        if (flight == null)
            return NotFound();

        if (flight.Status == FlightStatus.Cancelled)
            return Conflict();

        if (flight.Status != FlightStatus.Scheduled)
            return Ok();

        flight.Status = FlightStatus.CheckInOpen;

        await _db.SaveChangesAsync();

        await _bus.Publish(new CheckInOpened(
            flight.Id,
            DateTimeOffset.UtcNow
        ));

        return Accepted();
    }

    [HttpPost("{flightId:guid}/boarding/start")]
    public async Task<IActionResult> StartBoarding(Guid flightId)
    {
        var flight = await _db.Flights.FindAsync(flightId);

        if (flight == null)
            return NotFound();

        if (flight.Status == FlightStatus.Boarding ||
            flight.Status == FlightStatus.BoardingCompleted ||
            flight.Status == FlightStatus.Departed)
            return Ok();

        if (flight.Status != FlightStatus.CheckInOpen)
            return Conflict();

        flight.Status = FlightStatus.Boarding;

        await _db.SaveChangesAsync();

        await _bus.Publish(new BoardingStarted(
            flight.Id,
            DateTimeOffset.UtcNow
        ));

        return Accepted();
    }

    [HttpPost("{flightId:guid}/boarding/complete")]
    public async Task<IActionResult> CompleteBoarding(Guid flightId)
    {
        var flight = await _db.Flights.FindAsync(flightId);

        if (flight == null)
            return NotFound();

        if (flight.Status == FlightStatus.BoardingCompleted ||
            flight.Status == FlightStatus.Departed)
            return Ok();

        if (flight.Status != FlightStatus.Boarding)
            return Conflict();

        flight.Status = FlightStatus.BoardingCompleted;

        await _db.SaveChangesAsync();

        await _bus.Publish(new BoardingCompleted(
            flight.Id,
            DateTimeOffset.UtcNow
        ));

        return Accepted();
    }

    [HttpPost("{flightId:guid}/depart")]
    public async Task<IActionResult> DepartFlight(Guid flightId)
    {
        var flight = await _db.Flights.FindAsync(flightId);

        if (flight == null)
            return NotFound();

        if (flight.Status == FlightStatus.Departed)
            return Ok();

        if (flight.Status != FlightStatus.BoardingCompleted)
            return Conflict();

        flight.Status = FlightStatus.Departed;

        await _db.SaveChangesAsync();

        await _bus.Publish(new FlightDeparted(
            flight.Id,
            DateTimeOffset.UtcNow
        ));

        return Accepted();
    }

    [HttpPost("{flightId:guid}/cancel")]
    public async Task<IActionResult> CancelFlight(
        Guid flightId,
        [FromBody] CancelFlightRequest request)
    {
        var flight = await _db.Flights.FindAsync(flightId);

        if (flight == null)
            return NotFound();

        if (flight.Status == FlightStatus.Cancelled)
            return Ok();

        if (flight.Status == FlightStatus.BoardingCompleted ||
            flight.Status == FlightStatus.Departed)
            return Conflict();

        flight.Status = FlightStatus.Cancelled;

        await _db.SaveChangesAsync();

        await _bus.Publish(new FlightCancelled(
            flight.Id,
            request.Reason
        ));

        return Accepted();
    }


}