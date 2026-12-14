using System.ComponentModel.DataAnnotations;

namespace JustGo.Flights.OperationsConsole.DTOs;

public class DelayFlightRequest 
{
    [Required]
    public DateTimeOffset NewDepartureUtc { get; set; }

    [Required]
    public required string Reason { get; set; }
}