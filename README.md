# JustGo Flights

An event-driven flight operations system developed using .NET 10, PostgreSQL, RabbitMQ, Rebus, and Docker Compose.

## Architecture

The solution contains the following components:

- **Operations Console:** REST API for scheduling flights, assigning gates, delaying flights, opening check-in, managing boarding, departures, and cancellations.
- **Check-in / Boarding:** Tracks check-in and boarding status.
- **Ground Operations:** Manages turnaround tasks including fueling, catering, and cleaning.
- **Baggage Handling:** Tracks baggage loading and responds to boarding, cancellation, and turnaround changes.
- **Notifications:** Records flight delay and cancellation notifications.
- **Dashboard:** Provides a dashboard interface.
- **Contracts:** Shared integration event definitions.

Services communicate asynchronously through RabbitMQ using Rebus. Each service owns its PostgreSQL schema.

## Requirements

- Docker Desktop with Docker Compose
- .NET 10 SDK (for local development)

## Getting Started

1. Copy the environment example:

   cp .env.example .env

2. Set the PostgreSQL and RabbitMQ passwords in `.env`.

3. Start the complete system:

   docker compose up -d --build

4. Verify containers:

   docker compose ps

Database migrations are applied automatically during service startup.

## Service URLs

- Operations Console API: http://localhost:5249
- Dashboard: http://localhost:5117
- RabbitMQ Management: http://localhost:15672
- PostgreSQL: localhost:5433

RabbitMQ Management uses the credentials specified in `.env`.

## REST API

Base URL: http://localhost:5249

- POST /FlightScheduling
- POST /FlightScheduling/{flightId}/gate
- POST /FlightScheduling/{flightId}/delay
- POST /FlightScheduling/{flightId}/checkin/open
- POST /FlightScheduling/{flightId}/boarding/start
- POST /FlightScheduling/{flightId}/boarding/complete
- POST /FlightScheduling/{flightId}/depart
- POST /FlightScheduling/{flightId}/cancel

Example: create a flight

curl -X POST http://localhost:5249/FlightScheduling \
  -H "Content-Type: application/json" \
  -d '{
    "flightNumber": "JG100",
    "origin": "KEF",
    "destination": "LHR",
    "departureUtc": "2026-11-17T14:00:00Z"
  }'

The response contains a flightId that can be used in subsequent requests.

## Event-Driven Communication

The system publishes and consumes shared integration events:

- FlightScheduled
- GateAssigned
- FlightDelayed
- CheckInOpened
- BoardingStarted
- BoardingCompleted
- FlightDeparted
- FlightCancelled
- TurnaroundRescheduled

Services use dedicated RabbitMQ input and error queues.

## Reliability

- PostgreSQL data is persisted through Docker volumes.
- Services apply EF Core migrations during startup.
- RabbitMQ queues support asynchronous message processing.
- Handlers implement state checks to reduce duplicate updates and invalid state transitions.
- Workers can process queued events after restarting.
- Failed messages can be inspected through RabbitMQ Management.

## Development

Build the solution:

dotnet build

Validate Docker Compose:

docker compose config --quiet

View service logs:

docker compose logs -f

Stop the containers without deleting database volumes:

docker compose down

## Notes

Do not commit or submit the `.env` file because it contains credentials.

This project uses eventual consistency. Because message processing is asynchronous, database state across services may take time to converge.
