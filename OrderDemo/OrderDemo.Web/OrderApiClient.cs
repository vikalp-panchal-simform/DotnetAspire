using System.ComponentModel.DataAnnotations;

namespace OrderDemo.Web;

public sealed class OrderApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<OrderItem>> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        var orders = await httpClient.GetFromJsonAsync<List<OrderItem>>("/orders", cancellationToken);
        return orders ?? [];
    }

    public async Task<OrderItem?> CreateOrderAsync(NewOrder order, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "/orders",
            new CreateOrder(order.CustomerName, order.Product, order.Quantity, order.UnitPrice),
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderItem>(cancellationToken);
    }

    public async Task ConfirmOrderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync(
            $"/orders/{id}/status",
            new UpdateStatus("Confirmed"),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

public sealed record OrderItem(
    Guid Id,
    string CustomerName,
    string Product,
    int Quantity,
    decimal UnitPrice,
    string Status,
    DateTimeOffset CreatedAt)
{
    public decimal Total => Quantity * UnitPrice;
}

public sealed record CreateOrder(string CustomerName, string Product, int Quantity, decimal UnitPrice);

public sealed record UpdateStatus(string Status);

public sealed class NewOrder
{
    [Required]
    public string CustomerName { get; set; } = "";

    [Required]
    public string Product { get; set; } = "";

    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;

    [Range(0, 1_000_000)]
    public decimal UnitPrice { get; set; }
}
