using System.ComponentModel.DataAnnotations;

namespace JustGo.Flights.OperationsConsole.DTOs;

public class AssignGateRequest {

    [Required]
    // required = C# requires the property to be initialized when creating an object
    public required string Gate { get; set; }
}