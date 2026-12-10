namespace ShopFront.Api.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string ProductName { get; set; } = "";   // snapshot
    public int UnitPricePaise { get; set; }          // snapshot
    public int Quantity { get; set; }
}