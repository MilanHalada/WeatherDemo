# WeatherDemo Temperature API

ASP.NET Core 9 REST API that returns the last known temperature for supported cities.

## Endpoint

```http
GET /api/temperature/{city}
Authorization: Bearer <jwt>
```

Supported cities: `bratislava`, `praha`, `budapest`, `vieden`.

Example response:

```json
{
  "city": "bratislava",
  "temperatureC": 12.30,
  "measuredAtUtc": "2026-02-13T08:55:00+00:00"
}
```

## Architecture

Clean layered design:

| Project | Responsibility |
|---------|----------------|
| `WeatherDemo.Domain` | Cities, temperature reading, domain exceptions |
| `WeatherDemo.Application` | Use-cases, refresh schedule (09:00 / 16:00 UTC), abstractions |
| `WeatherDemo.Infrastructure` | WeatherAPI client (Polly retry + circuit breaker), Redis store, distributed refresh lock, background refresh |
| `WeatherDemo.Api` | HTTP, JWT auth, Swagger, Serilog, health checks |

### Resilience & scale

- API reads **only from cache** (Redis + in-process L1) — safe under high load across multiple instances.
- Background service refreshes from WeatherAPI at **09:00 and 16:00 UTC**, plus catch-up on startup.
- Redis distributed lock ensures a single instance performs the refresh.
- WeatherAPI outages are absorbed: the last successful reading stays served.
- Temperatures are rounded to **2 decimal places**.

## Local run

Development uses an in-memory store (`Redis:Enabled=false`) and the fake WeatherAPI on port `5055`.

```bash
dotnet restore
dotnet test

# Terminal 1 — fake WeatherAPI (required for cache refresh)
dotnet run --project src/WeatherDemo.FakeWeatherApi

# Terminal 2 — Temperature API
dotnet run --project src/WeatherDemo.Api
```

- Swagger: http://localhost:5080/swagger  
- Fake WeatherAPI: http://localhost:5055/1  

Issue a token (Development only):

```bash
curl -s -X POST http://localhost:5080/api/auth/token | jq -r .accessToken
```

Call the API (wait a second after startup so the background refresh can populate the cache):

```bash
TOKEN=$(curl -s -X POST http://localhost:5080/api/auth/token | jq -r .accessToken)
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/temperature/bratislava
```

## Docker Compose

Starts Redis, fake WeatherAPI (with intermittent failures), and the API:

```bash
docker compose up --build
```

- API: http://localhost:5080/swagger  
- Fake WeatherAPI: http://localhost:5055/1  

## Kubernetes

```bash
docker build -t weather-demo-api:latest .
docker build -t weather-demo-fake-weather:latest -f Dockerfile.fake-weather .
kubectl apply -f k8s/deployment.yaml
```

Update `weather-demo-secrets` before production use. The API deployment runs **3 replicas** sharing Redis.

## Configuration

| Key | Description |
|-----|-------------|
| `Jwt:*` | Bearer JWT issuer/audience/signing key (min 32 chars) |
| `WeatherApi:BaseUrl` | External WeatherAPI base URL (`https://nejakepocasie.net/` in production) |
| `Redis:Enabled` / `Redis:ConnectionString` | Distributed cache for multi-instance |
| `Serilog` | Structured logging |

## Tests

```bash
dotnet test
```

- Unit: schedule windows, domain rules, refresh resilience (keep last value on WeatherAPI failure)
- Integration: auth, 404 for unknown city, cached temperature response, health
