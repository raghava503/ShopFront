using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ShopFront.Api.Dtos;

namespace ShopFront.Tests;

public static class TestData
{
    // The API sends enums as text ("Paid"), so the tests must read them the same way.
    public static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static async Task<ProductResponse> CreateProductAsync(HttpClient admin, int stock, int pricePaise = 10_000)
    {
        var categories = await admin.GetFromJsonAsync<List<CategoryResponse>>("/api/categories");
        var response = await admin.PostAsJsonAsync("/api/products", new
        {
            name = $"Test-{Guid.NewGuid():N}",
            pricePaise,
            stock,
            categoryId = categories![0].Id
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductResponse>())!;
    }

    public static async Task AddToCartAsync(HttpClient customer, int productId, int quantity)
    {
        var response = await customer.PutAsJsonAsync($"/api/cart/items/{productId}", new { quantity });
        response.EnsureSuccessStatusCode();
    }

    public static async Task<OrderResponse> CheckoutAsync(HttpClient customer)
    {
        var response = await customer.PostAsync("/api/orders", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<OrderResponse>(Json))!;
    }

    public static async Task<OrderResponse> GetOrderAsync(HttpClient client, int orderId) =>
        (await client.GetFromJsonAsync<OrderResponse>($"/api/orders/{orderId}", Json))!;

    public static async Task<PaymentStartResponse> StartPaymentAsync(HttpClient customer, int orderId)
    {
        var response = await customer.PostAsync($"/api/payments/orders/{orderId}/start", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PaymentStartResponse>())!;
    }

    public static async Task<ProductResponse> GetProductAsync(HttpClient client, int productId) =>
        (await client.GetFromJsonAsync<ProductResponse>($"/api/products/{productId}"))!;
}