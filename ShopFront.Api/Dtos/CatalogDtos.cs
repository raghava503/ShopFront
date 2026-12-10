using System.ComponentModel.DataAnnotations;

namespace ShopFront.Api.Dtos;

public class CategoryRequest
{
    [Required, StringLength(80)]
    public string Name { get; set; } = "";
}

public record CategoryResponse(int Id, string Name);

public class ProductRequest
{
    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(1, 100_000_000)]
    public int PricePaise { get; set; }

    [Range(0, 100_000)]
    public int Stock { get; set; }

    [StringLength(500), Url]
    public string? ImageUrl { get; set; }

    public int CategoryId { get; set; }
}

public record ProductResponse(
    int Id, string Name, string? Description, int PricePaise, int Stock,
    string? ImageUrl, int CategoryId, string CategoryName);

public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);