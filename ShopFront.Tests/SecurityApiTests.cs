using System.Net;
using System.Net.Http.Json;

namespace ShopFront.Tests;

public class SecurityApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task AdminEndpoint_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/admin/ping");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_AsCustomer_Returns403()
    {
        var customer = await factory.CreateCustomerClientAsync();

        var response = await customer.GetAsync("/api/admin/ping");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_AsAdmin_Returns200()
    {
        var admin = await factory.CreateAdminClientAsync();

        var response = await admin.GetAsync("/api/admin/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AsCustomer_Returns403()
    {
        var customer = await factory.CreateCustomerClientAsync();

        var response = await customer.PostAsJsonAsync("/api/products",
            new { name = "Sneaky", pricePaise = 100, stock = 1, categoryId = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Order_OfAnotherCustomer_Returns404()
    {
        var admin = await factory.CreateAdminClientAsync();
        var product = await TestData.CreateProductAsync(admin, stock: 3);
        var alice = await factory.CreateCustomerClientAsync();
        var bob = await factory.CreateCustomerClientAsync();
        await TestData.AddToCartAsync(alice, product.Id, 1);
        var order = await TestData.CheckoutAsync(alice);

        var response = await bob.GetAsync($"/api/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}