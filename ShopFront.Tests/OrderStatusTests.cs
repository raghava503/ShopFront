using ShopFront.Api.Models;

namespace ShopFront.Tests;

public class OrderStatusTests
{
    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Paid, true)]
    [InlineData(OrderStatus.Paid, OrderStatus.Shipped, true)]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Paid, OrderStatus.Pending, false)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Paid, false)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Shipped, false)]
    public void CanMoveTo_FollowsTheStatusRules(OrderStatus from, OrderStatus to, bool expected)
    {
        var order = new Order { Status = from };

        Assert.Equal(expected, order.CanMoveTo(to));
    }

    [Fact]
    public void MoveTo_ValidTransition_ChangesStatus()
    {
        var order = new Order { Status = OrderStatus.Pending };

        order.MoveTo(OrderStatus.Paid);

        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public void MoveTo_InvalidTransition_Throws()
    {
        var order = new Order { Status = OrderStatus.Pending };

        Assert.Throws<InvalidOperationException>(() => order.MoveTo(OrderStatus.Shipped));
    }
}