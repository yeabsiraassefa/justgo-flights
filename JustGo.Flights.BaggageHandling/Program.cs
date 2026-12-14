using JustGo.Flights.BaggageHandling;
using JustGo.Flights.BaggageHandling.Data;
using JustGo.Flights.BaggageHandling.Handlers;
using JustGo.Flights.Contracts;
using Microsoft.EntityFrameworkCore;
using Rebus.Config;
using Rebus.Retry.Simple;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<BaggageDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("FlightsDb"),
        npgsql =>
        {
            npgsql.MigrationsHistoryTable(
                "__EFMigrationsHistory",
                "baggagehandling");
        });
});

builder.Services.AddRebusHandler<BaggageHandlingHandler>();

builder.Services.AddRebus(
    configure =>
    {
        var connectionString =
            builder.Configuration.GetConnectionString("RabbitMq")
            ?? throw new InvalidOperationException(
                "RabbitMq connection string is missing");

        configure.Transport(t => t.UseRabbitMq(
            connectionString,
            "justgo.flights.baggagehandling.input"));

        configure.Options(o => o.RetryStrategy(
            errorQueueName: "justgo.flights.baggagehandling.error"));

        return configure;
    },
    onCreated: async bus =>
    {
        await bus.Subscribe<TurnaroundRescheduled>();
        await bus.Subscribe<BoardingStarted>();
        await bus.Subscribe<BoardingCompleted>();
        await bus.Subscribe<FlightCancelled>();
    });

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<BaggageDbContext>();

    db.Database.Migrate();
}

host.Run();
