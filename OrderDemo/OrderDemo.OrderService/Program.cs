using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrderDemo.OrderService.Data;
using OrderDemo.OrderService.Models;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDataSource("ordersdb", configureSettings: settings =>
{
    if (string.IsNullOrWhiteSpace(settings.ConnectionString))
    {
        return;
    }

    // Docker Desktop publishes the container port on 127.0.0.1. "localhost" can
    // resolve to IPv6 and hang until Npgsql times out.
    var connection = new NpgsqlConnectionStringBuilder(settings.ConnectionString);
    if (string.Equals(connection.Host, "localhost", StringComparison.OrdinalIgnoreCase))
    {
        connection.Host = "127.0.0.1";
    }

    settings.ConnectionString = connection.ConnectionString;
});
builder.Services.AddDbContext<OrderDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>()));

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    var startupLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("OrderDemo.Startup");
    var connection = new NpgsqlConnectionStringBuilder(app.Configuration.GetConnectionString("ordersdb"));
    startupLogger.LogInformation("Connecting to Postgres at {Host}:{Port}, database {Database}.", connection.Host, connection.Port, connection.Database);

    const int maxAttempts = 10;
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            await db.Database.EnsureCreatedAsync();
            break;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            startupLogger.LogWarning(ex, "Postgres is not ready (attempt {Attempt} of {MaxAttempts}).", attempt, maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }

    if (!await db.Orders.AnyAsync())
    {
        db.Orders.AddRange(
            new Order
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                CustomerName = "Ada Lovelace",
                Product = "Notebook",
                Quantity = 2,
                UnitPrice = 12.50m,
                Status = OrderStatus.Confirmed,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-2)
            },
            new Order
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                CustomerName = "Grace Hopper",
                Product = "Keyboard",
                Quantity = 1,
                UnitPrice = 79.00m,
                Status = OrderStatus.Pending,
                CreatedAt = DateTimeOffset.UtcNow.AddHours(-5)
            });
        await db.SaveChangesAsync();
    }
}

app.MapGet("/", () => "Order API is running. Open /orders to list orders.");

app.MapGet("/orders", async (OrderDbContext db, CancellationToken cancellationToken) =>
{
    var orders = await db.Orders
        .OrderByDescending(order => order.CreatedAt)
        .ToListAsync(cancellationToken);

    return Results.Ok(orders.Select(ToResponse));
});

app.MapGet("/orders/{id:guid}", async (Guid id, OrderDbContext db, CancellationToken cancellationToken) =>
{
    var order = await db.Orders.FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    return order is null ? Results.NotFound() : Results.Ok(ToResponse(order));
});

app.MapPost("/orders", async (CreateOrderRequest request, OrderDbContext db, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.CustomerName)
        || string.IsNullOrWhiteSpace(request.Product)
        || request.Quantity <= 0
        || request.UnitPrice < 0)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["order"] = ["Customer name, product, a positive quantity, and a non-negative price are required."]
        });
    }

    var order = new Order
    {
        Id = Guid.NewGuid(),
        CustomerName = request.CustomerName.Trim(),
        Product = request.Product.Trim(),
        Quantity = request.Quantity,
        UnitPrice = request.UnitPrice,
        Status = OrderStatus.Pending,
        CreatedAt = DateTimeOffset.UtcNow
    };

    db.Orders.Add(order);
    await db.SaveChangesAsync(cancellationToken);
    return Results.Created($"/orders/{order.Id}", ToResponse(order));
});

app.MapPut("/orders/{id:guid}/status", async (Guid id, UpdateOrderStatusRequest request, OrderDbContext db, CancellationToken cancellationToken) =>
{
    if (!Enum.TryParse<OrderStatus>(request.Status, ignoreCase: true, out var status))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["status"] = ["Status must be Pending or Confirmed."]
        });
    }

    var order = await db.Orders.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    if (order is null)
    {
        return Results.NotFound();
    }

    order.Status = status;
    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok(ToResponse(order));
});

app.MapDefaultEndpoints();
app.Run();

static OrderResponse ToResponse(Order order) =>
    new(order.Id, order.CustomerName, order.Product, order.Quantity, order.UnitPrice, order.Status.ToString(), order.CreatedAt);

record CreateOrderRequest(string CustomerName, string Product, int Quantity, decimal UnitPrice);
record UpdateOrderStatusRequest(string Status);
record OrderResponse(Guid Id, string CustomerName, string Product, int Quantity, decimal UnitPrice, string Status, DateTimeOffset CreatedAt);
