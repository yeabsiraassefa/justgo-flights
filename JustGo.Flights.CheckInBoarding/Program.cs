using JustGo.Flights.CheckInBoarding;
using JustGo.Flights.CheckInBoarding.Data;
using Microsoft.EntityFrameworkCore;
using Rebus.Config;
using Rebus.Retry.Simple;
using JustGo.Flights.Contracts;
using JustGo.Flights.CheckInBoarding.Handlers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<CheckInDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("FlightsDb"),
        npgsqlOptions =>
        {
            npgsqlOptions.MigrationsHistoryTable(
                "__EFMigrationsHistory",
                "checkinboarding"
            );
        }
    );
});

// This registers the handler it tells rebus thaht our application has handler class called GateAssignedHandler
// Rebus inspects the handler and discovers that it handles messages of type GateAssigned
builder.Services.AddRebusHandler<GateAssignedHandler>();
builder.Services.AddRebusHandler<FlightDelayedHandler>();
builder.Services.AddRebusHandler<CheckInOpenedHandler>();
builder.Services.AddRebusHandler<BoardingStartedHandler>();
builder.Services.AddRebusHandler<FlightDepartedHandler>();
builder.Services.AddRebusHandler<FlightCancelledHandler>();

builder.Services.AddRebus(configure => {
    var ConnectionString = builder.Configuration.GetConnectionString("RabbitMq");

    configure.Transport(async t => t.UseRabbitMq(ConnectionString, "justgo.flights.checkinboarding.input"));

    configure.Options( o => o.RetryStrategy(errorQueueName: "justgo.flights.checkinboarding.error"));

    return configure;

    },
    onCreated: async bus =>
    {
        await bus.Subscribe<GateAssigned>();
        await bus.Subscribe<FlightDelayed>();
        await bus.Subscribe<CheckInOpened>();
        await bus.Subscribe<BoardingStarted>();
        await bus.Subscribe<FlightDeparted>();
        await bus.Subscribe<FlightCancelled>();
    }

);
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<CheckInDbContext>();

    db.Database.Migrate();
}

host.Run();
