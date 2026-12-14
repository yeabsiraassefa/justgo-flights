using JustGo.Flights.GroundOperations;
using JustGo.Flights.GroundOperations.Data;
using JustGo.Flights.GroundOperations.Handlers;
using JustGo.Flights.Contracts;
using Microsoft.EntityFrameworkCore;
using Rebus.Config;
using Rebus.Retry.Simple;


var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<GroundOperationsDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("FlightsDb"),
        npgsql =>
        {
            npgsql.MigrationsHistoryTable(
                "__EFMigrationsHistory",
                "groundoperations"
            );
        }
    );
});

builder.Services.AddRebusHandler<GroundOperationsHandler>();

builder.Services.AddRebus(
    configure =>
    {
        var connectionString =
            builder.Configuration.GetConnectionString("RabbitMq")
            ?? throw new InvalidOperationException(
                "RabbitMq connection string is missing");

        configure.Transport(t => t.UseRabbitMq(
            connectionString,
            "justgo.flights.groundoperations.input"));

        configure.Options(o => o.RetryStrategy(
            errorQueueName: "justgo.flights.groundoperations.error"));

        return configure;
    },
    onCreated: async bus =>
    {
        await bus.Subscribe<FlightScheduled>();
        await bus.Subscribe<GateAssigned>();
        await bus.Subscribe<FlightDelayed>();
        await bus.Subscribe<CheckInOpened>();
        await bus.Subscribe<BoardingStarted>();
        await bus.Subscribe<BoardingCompleted>();
        await bus.Subscribe<FlightDeparted>();
        await bus.Subscribe<FlightCancelled>();
    });

builder.Services.AddHostedService<Worker>();


var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<GroundOperationsDbContext>();

    db.Database.Migrate();
}

host.Run();
