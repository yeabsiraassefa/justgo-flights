
using JustGo.Flights.Contracts;
using JustGo.Flights.Notification;
using JustGo.Flights.Notifications.Data;
using JustGo.Flights.Notifications.Handlers;
using Microsoft.EntityFrameworkCore;
using Rebus.Config;
using Rebus.Retry.Simple;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<NotificationsDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("FlightsDb"),
        npgsql =>
        {
            npgsql.MigrationsHistoryTable(
                "__EFMigrationsHistory",
                "notifications");
        });
});

builder.Services.AddRebusHandler<NotificationHandler>();

builder.Services.AddRebus(
    configure =>
    {
        var connectionString =
            builder.Configuration.GetConnectionString("RabbitMq")
            ?? throw new InvalidOperationException(
                "RabbitMq connection string is missing");

        configure.Transport(t => t.UseRabbitMq(
            connectionString,
            "justgo.flights.notifications.input"));

        configure.Options(o => o.RetryStrategy(
            errorQueueName: "justgo.flights.notifications.error"));

        return configure;
    },
    onCreated: async bus =>
    {
        await bus.Subscribe<FlightDelayed>();
        await bus.Subscribe<FlightCancelled>();
    });

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<NotificationsDbContext>();

    db.Database.Migrate();
}

host.Run();
