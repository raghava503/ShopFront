using System.Net;
using System.Net.Http.Json;
using ShopFront.Api.Dtos;
using ShopFront.Api.Models;

namespace ShopFront.Tests;

public class CheckoutApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Checkout_CreatesOrder_ReducesStock_AndClearsCart()
    {
        var admin = await factory.CreateAdminClientAsync();
        var product = await TestData.CreateProductAsync(admin, stock: 5, pricePaise: 25_000);
        var customer = await factory.CreateCustomerClientAsync();
        await TestData.AddToCartAsync(customer, product.Id, 2);

        var order = await TestData.CheckoutAsync(customer);

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(50_000, order.TotalPaise);
        Assert.Equal(3, (await TestData.GetProductAsync(admin, product.Id)).Stock);
        var cart = await customer.GetFromJsonAsync<CartResponse>("/api/cart");
        Assert.Empty(cart!.Lines);
    }

    [Fact]
    public async Task Order_KeepsOriginalPrice_WhenProductPriceChanges()
    {
        var admin = await factory.CreateAdminClientAsync();
        var product = await TestData.CreateProductAsync(admin, stock: 5, pricePaise: 10_000);
        var customer = await factory.CreateCustomerClientAsync();
        await TestData.AddToCartAsync(customer, product.Id, 1);
        var order = await TestData.CheckoutAsync(customer);

        var update = await admin.PutAsJsonAsync($"/api/products/{product.Id}", new
        {
            name = product.Name,
            pricePaise = 99_000,
            stock = 5,
            categoryId = product.CategoryId
        });
        var fetched = await TestData.GetOrderAsync(customer, order.Id);

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(10_000, fetched.Items[0].UnitPricePaise);
    }

    [Fact]
    public async Task Checkout_WithEmptyCart_Returns400()
    {
        var customer = await factory.CreateCustomerClientAsync();

        var response = await customer.PostAsync("/api/orders", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_WithInsufficientStock_Returns409_AndCreatesNothing()
    {
        var admin = await factory.CreateAdminClientAsync();
        var product = await TestData.CreateProductAsync(admin, stock: 1);
        var customer = await factory.CreateCustomerClientAsync();
        await TestData.AddToCartAsync(customer, product.Id, 2);

        var response = await customer.PostAsync("/api/orders", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(1, (await TestData.GetProductAsync(admin, product.Id)).Stock);
        var orders = await customer.GetFromJsonAsync<List<OrderResponse>>("/api/orders", TestData.Json);
        Assert.Empty(orders!);
    }

    [Fact]
    public async Task ManyBuyersFightForTwoItems_OnlyTwoSucceed_AndStockNeverGoesNegative()
    {
        var admin = await factory.CreateAdminClientAsync();
        var product = await TestData.CreateProductAsync(admin, stock: 2);

        var buyers = new List<HttpClient>();
        for (var i = 0; i < 6; i++)
        {
            var buyer = await factory.CreateCustomerClientAsync();
            await TestData.AddToCartAsync(buyer, product.Id, 1);
            buyers.Add(buyer);
        }

        var responses = await Task.WhenAll(buyers.Select(b => b.PostAsync("/api/orders", null)));

        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, (await TestData.GetProductAsync(admin, product.Id)).Stock);
    }
}