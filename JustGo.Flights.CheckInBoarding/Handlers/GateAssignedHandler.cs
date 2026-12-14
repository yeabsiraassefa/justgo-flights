using JustGo.Flights.Contracts;
using JustGo.Flights.CheckInBoarding.Data;
using JustGo.Flights.CheckInBoarding.Models;
using Microsoft.EntityFrameworkCore;
using Rebus.Handlers;

namespace JustGo.Flights.CheckInBoarding.Handlers;

// IHandleMessages<T> is a generic interface provided by Rebus. T represents tyep we choose
public class GateAssignedHandler : IHandleMessages<GateAssigned>
{
    // this stores refrence to our datbase context. 
    // we need it becaue our handler must sve gate information to the datbase
    private readonly CheckInDbContext _db;
    // This store reference to a logging service
    // Ilogger<T> is a generic interface provided by .Net
    private readonly ILogger<GateAssignedHandler> _logger;

    public GateAssignedHandler(CheckInDbContext dbContext, ILogger<GateAssignedHandler> logger) {
        _db = dbContext;
        _logger = logger;
    }

    // message holds flightID and gate according to our GateAssigned in contract 
    public async Task Handle(GateAssigned message) {
        // we check whther our Check-in / Boarding database already contain a flight with this ID?
        var flight = await _db.Flights
            .FirstOrDefaultAsync(f => f.Id == message.FlightId);

        // If the flight doesnt exist, create it
        if (flight == null) {
            flight = new CheckInFlight {
                Id = message.FlightId,
                Gate = message.Gate,
                Status = CheckInStatus.Scheduled
            };

            _db.Flights.Add(flight);
        }
        else if (flight.Gate == message.Gate) {
            _logger.LogInformation (
                "Gate {Gate} already assigned to flight {FlightId}",
                message.Gate,
                message.FlightId
            );

            return;
        }
        else {
            // If gate is differnt update it
            flight.Gate = message.Gate;
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Assigned gate {Gate} to flight {FlightId}",
            message.Gate,
            message.FlightId
        );
    }

}