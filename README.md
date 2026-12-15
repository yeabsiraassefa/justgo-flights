# JustGo Flights

JustGo Flights models the work behind a flight from scheduling to departure. The Operations Console accepts HTTP requests. The other services react to flight events through RabbitMQ and Rebus.

For example, delaying a flight changes its schedule and triggers a delay notification. The notification service processes the event independently, so its records can briefly lag behind the scheduling API.

## Architecture

- **Operations Console:** REST API for scheduling flights, assigning gates, delaying flights, opening check-in, managing boarding, departures, and cancellations.
- **Check-in / Boarding:** Tracks check-in and boarding status.
- **Ground Operations:** Manages turnaround tasks including fueling, catering, and cleaning.
- **Baggage Handling:** Tracks baggage loading and responds to boarding, cancellation, and turnaround changes.
- **Notifications:** Records flight delay and cancellation notifications.
- **Dashboard:** Displays flight updates.
- **Contracts:** Shared integration event definitions.

Services communicate asynchronously through RabbitMQ using Rebus. Each service that persists flight data owns its PostgreSQL schema.


## Run locally

Use Docker Desktop with Compose. The .NET 10 SDK is only required to build the solution outside Docker.

```bash
cp .env.example .env
```

Set the PostgreSQL and RabbitMQ passwords in `.env` and keep the file out of Git. Start the services from the solution directory.

```bash
docker compose up -d --build
docker compose ps
```

Services apply their EF Core migrations at startup.

## Service URLs

- Operations Console API: http://localhost:5249
- Dashboard: http://localhost:5117
- RabbitMQ Management: http://localhost:15672
- PostgreSQL: localhost:5433

RabbitMQ Management uses the credentials specified in `.env`.

## Schedule a flight

Choose a future departure time in UTC. The API returns a `flightId` for subsequent requests.

```bash
curl -X POST http://localhost:5249/FlightScheduling \
  -H "Content-Type: application/json" \
  -d '{
    "flightNumber": "JG100",
    "origin": "KEF",
    "destination": "LHR",
    "departureUtc": "2030-06-17T14:00:00Z"
  }'
```

Open the [dashboard](http://localhost:5117) to follow updates. Use [RabbitMQ Management](http://localhost:15672) to inspect queues if an update is delayed.

## Flight operations

All routes use `POST` on the Operations Console at http://localhost:5249.

- `/FlightScheduling`
- `/FlightScheduling/{flightId}/gate`
- `/FlightScheduling/{flightId}/delay`
- `/FlightScheduling/{flightId}/checkin/open`
- `/FlightScheduling/{flightId}/boarding/start`
- `/FlightScheduling/{flightId}/boarding/complete`
- `/FlightScheduling/{flightId}/depart`
- `/FlightScheduling/{flightId}/cancel`

## Events and recovery

`FlightScheduled`, `GateAssigned`, `FlightDelayed`, `CheckInOpened`, `BoardingStarted`, `BoardingCompleted`, `FlightDeparted`, `FlightCancelled`, `TurnaroundRescheduled`

Each service has its own input and error queues. Workers can resume processing queued messages after a restart. Handlers check the current state to reduce duplicate updates and prevent invalid transitions.

## Development

| Task | Command |
| --- | --- |
| Build the solution | `dotnet build` |
| Validate Compose configuration | `docker compose config --quiet` |
| Follow service logs | `docker compose logs -f` |
| Stop containers and keep database volumes | `docker compose down` |
