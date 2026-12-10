using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFront.Api.Data;
using ShopFront.Api.Dtos;
using ShopFront.Api.Models;

namespace ShopFront.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(AppDb db) : ControllerBase
{
    private static readonly Expression<Func<Product, ProductResponse>> ToResponse = p =>
        new ProductResponse(p.Id, p.Name, p.Description, p.PricePaise, p.Stock,
                            p.ImageUrl, p.CategoryId, p.Category!.Name);

    [HttpGet]
    public async Task<PagedResult<ProductResponse>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.Products.AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId);

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.PricePaise).ThenBy(p => p.Id),
            "price_desc" => query.OrderByDescending(p => p.PricePaise).ThenBy(p => p.Id),
            _ => query.OrderBy(p => p.Name).ThenBy(p => p.Id)
        };

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ToResponse).ToListAsync();

        return new PagedResult<ProductResponse>(items, total, page, pageSize);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(int id)
    {
        var product = await db.Products.AsNoTracking()
            .Where(p => p.Id == id && p.IsActive)
            .Select(ToResponse)
            .FirstOrDefaultAsync();

        if (product is null) return NotFound();
        return product;
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request)
    {
        var category = await db.Categories.FindAsync(request.CategoryId);
        if (category is null) return CategoryNotFound();

        var product = new Product
        {
            Name = request.Name,
            Description = request.Description,
            PricePaise = request.PricePaise,
            Stock = request.Stock,
            ImageUrl = request.ImageUrl,
            CategoryId = request.CategoryId
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var response = new ProductResponse(product.Id, product.Name, product.Description,
            product.PricePaise, product.Stock, product.ImageUrl, product.CategoryId, category.Name);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, response);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductRequest request)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null) return NotFound();

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return CategoryNotFound();

        product.Name = request.Name;
        product.Description = request.Description;
        product.PricePaise = request.PricePaise;
        product.Stock = request.Stock;
        product.ImageUrl = request.ImageUrl;
        product.CategoryId = request.CategoryId;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null) return NotFound();

        product.IsActive = false;   // soft delete: order history stays intact
        await db.SaveChangesAsync();
        return NoContent();
    }

    private ActionResult CategoryNotFound()
    {
        ModelState.AddModelError(nameof(ProductRequest.CategoryId), "Category does not exist.");
        return ValidationProblem(ModelState);
    }
}