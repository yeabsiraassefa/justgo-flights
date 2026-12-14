using Rebus.Config;
using JustGo.Flights.OperationsConsole.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<FlightsDbContext>(options => {
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("FlightsDb"),
        npgsqlOptions =>
        {
            npgsqlOptions.MigrationsHistoryTable(
                "__EFMigrationsHistory",
                "operationsconsole"
            );
        }
    );

});
builder.Services.AddControllers();
// 
builder.Services.AddRebus(configure => {
    var GetConnectionString = builder.Configuration.GetConnectionString("RabbitMq");

    // In here it says to use reabbitmq as the message broker adn 
    // this serivce only publishes/sends is one way client it doesnt recieve
    configure.Transport(async t =>  t.UseRabbitMqAsOneWayClient(GetConnectionString));

    return configure;
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// app.UseHttpsRedirection();

// Makes our controller endpoints accesible
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<FlightsDbContext>();

    db.Database.Migrate();
}


app.Run();

