using System.ComponentModel.DataAnnotations;
using ShopFront.Api.Models;

namespace ShopFront.Api.Dtos;

public class CartItemRequest
{
    [Range(1, 10)]
    public int Quantity { get; set; }
}

public record CartLineResponse(int ProductId, string ProductName, int UnitPricePaise, int Quantity, long LineTotalPaise);
public record CartResponse(List<CartLineResponse> Lines, long TotalPaise);

public record OrderItemResponse(int ProductId, string ProductName, int UnitPricePaise, int Quantity, long LineTotalPaise);
public record OrderResponse(int Id, DateTime CreatedAtUtc, OrderStatus Status, long TotalPaise, List<OrderItemResponse> Items);

public class UpdateOrderStatusRequest
{
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus Status { get; set; }
}