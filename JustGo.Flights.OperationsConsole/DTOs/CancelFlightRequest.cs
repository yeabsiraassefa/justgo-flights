using System.ComponentModel.DataAnnotations;

namespace JustGo.Flights.OperationsConsole.DTOs;

public class CancelFlightRequest
{
    [Required]
    public required string Reason { get; set; }
}
