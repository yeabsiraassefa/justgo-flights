namespace JustGo.Flights.OperationsConsole.Models;

// Enum represents a fixed set of possible values  
// Flightstatus must be one of this values
public enum FlightStatus { 
    Scheduled,
    CheckInOpen,
    Boarding,
    BoardingCompleted,
    Departed,
    Cancelled,
}