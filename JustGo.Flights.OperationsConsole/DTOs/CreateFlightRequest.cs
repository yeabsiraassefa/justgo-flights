using System.ComponentModel.DataAnnotations;

namespace JustGo.Flights.OperationsConsole.DTOs;

public class CreateFlightRequest
{
    [Required] // is a data annotation used for validation.
    public required string FlightNumber { get; set; }

    [Required]
    public required string Origin { get; set; }

    [Required]
    public required string Destination { get; set; }

    [Required]
    public required DateTimeOffset DepartureUtc { get; set; }
}
