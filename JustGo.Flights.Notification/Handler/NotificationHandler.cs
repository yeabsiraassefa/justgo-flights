
using JustGo.Flights.Contracts;
using JustGo.Flights.Notifications.Data;
using JustGo.Flights.Notifications.Models;
using Microsoft.EntityFrameworkCore;
using Rebus.Handlers;

namespace JustGo.Flights.Notifications.Handlers;

public class NotificationHandler :
    IHandleMessages<FlightDelayed>,
    IHandleMessages<FlightCancelled>
{
    private readonly NotificationsDbContext _db;
    private readonly ILogger<NotificationHandler> _logger;

    public NotificationHandler(
        NotificationsDbContext db,
        ILogger<NotificationHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(FlightDelayed message)
    {
        var exists = await _db.Notifications.AnyAsync(n =>
            n.FlightId == message.FlightId &&
            n.Type == NotificationType.Delayed &&
            n.NewDepartureUtc == message.NewDepartureTime);

        if (exists)
        {
            _logger.LogInformation(
                "Duplicate delay notification ignored for {FlightId}",
                message.FlightId);
            return;
        }

        _db.Notifications.Add(new FlightNotification
        {
            FlightId = message.FlightId,
            Type = NotificationType.Delayed,
            NewDepartureUtc = message.NewDepartureTime,
            Reason = message.Reason
        });

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Saved delay notification for {FlightId}: {Time}",
            message.FlightId, message.NewDepartureTime);
    }

    public async Task Handle(FlightCancelled message)
    {
        var exists = await _db.Notifications.AnyAsync(n =>
            n.FlightId == message.FlightId &&
            n.Type == NotificationType.Cancelled);

        if (exists)
        {
            _logger.LogInformation(
                "Duplicate cancellation notification ignored for {FlightId}",
                message.FlightId);
            return;
        }

        _db.Notifications.Add(new FlightNotification
        {
            FlightId = message.FlightId,
            Type = NotificationType.Cancelled,
            Reason = message.Reason
        });

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Saved cancellation notification for {FlightId}: {Reason}",
            message.FlightId, message.Reason);
    }
}
