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
public class CartController(AppDb db) : ControllerBase
{
    [HttpGet]
    public async Task<CartResponse> Get()
    {
        var userId = User.GetUserId();
        var lines = await db.CartItems.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Id)
            .Select(c => new CartLineResponse(
                c.ProductId, c.Product!.Name, c.Product.PricePaise, c.Quantity,
                (long)c.Product.PricePaise * c.Quantity))
            .ToListAsync();

        return new CartResponse(lines, lines.Sum(l => l.LineTotalPaise));
    }

    [HttpPut("items/{productId:int}")]
    public async Task<IActionResult> SetQuantity(int productId, CartItemRequest request)
    {
        var userId = User.GetUserId();

        if (!await db.Products.AnyAsync(p => p.Id == productId && p.IsActive))
            return NotFound();

        var item = await db.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

        if (item is null)
            db.CartItems.Add(new CartItem { UserId = userId, ProductId = productId, Quantity = request.Quantity });
        else
            item.Quantity = request.Quantity;

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        var userId = User.GetUserId();
        var removed = await db.CartItems
            .Where(c => c.UserId == userId && c.ProductId == productId)
            .ExecuteDeleteAsync();

        return removed == 0 ? NotFound() : NoContent();
    }
}