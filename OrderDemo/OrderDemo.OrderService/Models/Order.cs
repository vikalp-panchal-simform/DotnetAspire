namespace OrderDemo.OrderService.Models;

public sealed class Order
{
    public Guid Id { get; set; }

    public string CustomerName { get; set; } = "";

    public string Product { get; set; } = "";

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public OrderStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

public enum OrderStatus
{
    Pending,
    Confirmed
}
