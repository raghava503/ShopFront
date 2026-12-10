using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFront.Api.Data;
using ShopFront.Api.Dtos;
using ShopFront.Api.Models;

namespace ShopFront.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(AppDb db) : ControllerBase
{
    [HttpGet]
    public async Task<List<CategoryResponse>> GetAll() =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name))
            .ToListAsync();

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request)
    {
        if (await db.Categories.AnyAsync(c => c.Name == request.Name))
            return Problem(title: "Category already exists",
                           statusCode: StatusCodes.Status409Conflict);

        var category = new Category { Name = request.Name };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return Created($"/api/categories/{category.Id}", new CategoryResponse(category.Id, category.Name));
    }
}