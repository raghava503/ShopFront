namespace ShopFront.Api.Models;

public enum OrderStatus { Pending, Paid, Shipped }

public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public long TotalPaise { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public string? GatewayOrderId { get; set; }
    public string? PaymentId { get; set; }
    public bool CanMoveTo(OrderStatus next) => (Status, next) switch
    {
        (OrderStatus.Pending, OrderStatus.Paid) => true,
        (OrderStatus.Paid, OrderStatus.Shipped) => true,
        _ => false
    };

    public void MoveTo(OrderStatus next)
    {
        if (!CanMoveTo(next))
            throw new InvalidOperationException($"An order cannot go from {Status} to {next}.");
        Status = next;
    }
}