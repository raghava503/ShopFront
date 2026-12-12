using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFront.Api.Data;
using ShopFront.Api.Dtos;
using ShopFront.Api.Extensions;
using ShopFront.Api.Models;

namespace ShopFront.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class OrdersController(AppDb db, TimeProvider time) : ControllerBase
{
   [HttpPost]
public async Task<ActionResult<OrderResponse>> Checkout()
{
    var userId = User.GetUserId();
    var strategy = db.Database.CreateExecutionStrategy();

    // Everything inside runs as one retriable unit: if the connection drops mid-checkout,
    // the whole block, transaction included, starts again from the top.
    return await strategy.ExecuteAsync<ActionResult<OrderResponse>>(async () =>
    {
        db.ChangeTracker.Clear();

        var cart = await db.CartItems
            .Where(c => c.UserId == userId)
            .Select(c => new { c.ProductId, c.Quantity, c.Product!.Name, c.Product.PricePaise, c.Product.IsActive })
            .ToListAsync();

        if (cart.Count == 0)
            return Problem(title: "Your cart is empty", statusCode: StatusCodes.Status400BadRequest);

        if (cart.Any(c => !c.IsActive))
            return Problem(title: "A product in your cart is no longer available",
                           statusCode: StatusCodes.Status409Conflict);

        await using var tx = await db.Database.BeginTransactionAsync();

        foreach (var line in cart)
        {
            var updated = await db.Products
                .Where(p => p.Id == line.ProductId && p.IsActive && p.Stock >= line.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - line.Quantity));

            if (updated == 0)
            {
                await tx.RollbackAsync();
                return Problem(title: "Not enough stock",
                               detail: $"'{line.Name}' does not have {line.Quantity} left in stock.",
                               statusCode: StatusCodes.Status409Conflict);
            }
        }

        var order = new Order
        {
            UserId = userId,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
            Items = cart.Select(c => new OrderItem
            {
                ProductId = c.ProductId,
                ProductName = c.Name,
                UnitPricePaise = c.PricePaise,
                Quantity = c.Quantity
            }).ToList()
        };
        order.TotalPaise = order.Items.Sum(i => (long)i.UnitPricePaise * i.Quantity);

        db.Orders.Add(order);
        await db.CartItems.Where(c => c.UserId == userId).ExecuteDeleteAsync();
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToResponse(order));
    });
}
    [HttpGet]
    public async Task<List<OrderResponse>> GetMine()
    {
        var userId = User.GetUserId();
        var orders = await db.Orders.AsNoTracking().Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAtUtc).ThenByDescending(o => o.Id)
            .ToListAsync();

        return orders.Select(ToResponse).ToList();
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("all")]
    public async Task<List<OrderResponse>> GetAll()
    {
        var orders = await db.Orders.AsNoTracking().Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAtUtc).ThenByDescending(o => o.Id)
            .ToListAsync();

        return orders.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderResponse>> GetById(int id)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var order = await db.Orders.AsNoTracking().Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && (isAdmin || o.UserId == userId));

        if (order is null) return NotFound();
        return ToResponse(order);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        if (!order.CanMoveTo(request.Status))
            return Problem(title: "Invalid status change",
                           detail: $"An order cannot go from {order.Status} to {request.Status}.",
                           statusCode: StatusCodes.Status409Conflict);

        order.MoveTo(request.Status);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static OrderResponse ToResponse(Order o) => new(
        o.Id, o.CreatedAtUtc, o.Status, o.TotalPaise,
        o.Items.Select(i => new OrderItemResponse(
            i.ProductId, i.ProductName, i.UnitPricePaise, i.Quantity,
            (long)i.UnitPricePaise * i.Quantity)).ToList());
}