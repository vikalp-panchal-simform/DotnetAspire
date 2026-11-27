# .NET Aspire Order Demo

A demonstration application for .NET Aspire that shows how to run and connect a Blazor web application, a minimal API order service, and PostgreSQL from a single orchestrated development environment.

## Architecture

The solution contains four projects:

- **OrderDemo.AppHost** - Aspire orchestration project that starts PostgreSQL and both application services.
- **OrderDemo.OrderService** - ASP.NET Core minimal API backed by PostgreSQL and Entity Framework Core.
- **OrderDemo.Web** - Interactive Blazor Server application for creating and confirming orders.
- **OrderDemo.ServiceDefaults** - Shared service configuration for health checks, resilience, service discovery, and OpenTelemetry.

```text
Blazor Web UI
     |
     | Aspire service discovery
     v
Order API
     |
     | Entity Framework Core / Npgsql
     v
PostgreSQL
```

## Features

- Create orders with a customer name, product, quantity, and unit price.
- View orders and calculate their totals.
- Confirm pending orders.
- PostgreSQL database with a persistent Aspire data volume.
- Automatic database creation and demo seed data.
- Built-in health endpoints, service discovery, and application observability.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) or another local container runtime
- Visual Studio 2022 with the .NET Aspire workload, or VS Code with C# tooling

## Run the application

From the workspace root:

```powershell
cd .\OrderDemo
dotnet run --project .\OrderDemo.AppHost\OrderDemo.AppHost.csproj
```

When Aspire starts, open the dashboard URL shown in the terminal. Use the dashboard to launch the web application and inspect resources, logs, traces, and health checks.

The web application is registered as `web`, and the API is registered as `orderservice`.

## Order API

The order service exposes these endpoints:

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/orders` | Return all orders |
| `GET` | `/orders/{id}` | Return an order by ID |
| `POST` | `/orders` | Create a pending order |
| `PUT` | `/orders/{id}/status` | Update an order status |
| `GET` | `/health` | Health check endpoint |

Example request:

```http
POST /orders
Content-Type: application/json

{
  "customerName": "Alan Turing",
  "product": "Monitor",
  "quantity": 2,
  "unitPrice": 249.99
}
```

The API accepts `Pending` or `Confirmed` when updating an order status.

## Data persistence

The AppHost creates a PostgreSQL container named `postgres` with a named volume called `orders-data`. The database is named `ordersdb`.

On first startup, the order service creates the database schema and inserts example orders when the table is empty.

## Solution structure

```text
OrderDemo/
├── OrderDemo.AppHost/         # Aspire orchestration
├── OrderDemo.OrderService/    # Minimal API + EF Core
├── OrderDemo.Web/             # Blazor Server UI
└── OrderDemo.ServiceDefaults/ # Shared Aspire configuration
```

## Useful commands

Build the solution:

```powershell
cd .\OrderDemo
dotnet build .\OrderDemo.sln
```

Run the application:

```powershell
dotnet run --project .\OrderDemo.AppHost\OrderDemo.AppHost.csproj
```

Check an API endpoint directly from the Aspire dashboard resource URL or with PowerShell:

```powershell
Invoke-RestMethod -Uri "https://localhost:<orderservice-port>/orders"
```

Replace `<orderservice-port>` with the order service URL shown in the Aspire dashboard.
