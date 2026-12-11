using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ShopFront.Api.Models;

namespace ShopFront.Tests;

public class PaymentApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<(HttpClient Customer, int OrderId, string GatewayOrderId)> PendingOrderWithPaymentAsync()
    {
        var admin = await factory.CreateAdminClientAsync();
        var product = await TestData.CreateProductAsync(admin, stock: 5);
        var customer = await factory.CreateCustomerClientAsync();
        await TestData.AddToCartAsync(customer, product.Id, 1);
        var order = await TestData.CheckoutAsync(customer);
        var payment = await TestData.StartPaymentAsync(customer, order.Id);
        return (customer, order.Id, payment.GatewayOrderId);
    }

    private static async Task<HttpResponseMessage> SendWebhookAsync(HttpClient client, string gatewayOrderId, string signature)
    {
        var body = JsonSerializer.Serialize(new
        {
            @event = "payment.captured",
            payload = new { payment = new { entity = new { id = "pay_hook1", order_id = gatewayOrderId } } }
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments/webhook")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Razorpay-Signature",
            signature == "VALID" ? FakePaymentGateway.Sign(body) : signature);

        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Verify_WithValidSignature_MarksOrderPaid()
    {
        var (customer, orderId, gatewayOrderId) = await PendingOrderWithPaymentAsync();

        var response = await customer.PostAsJsonAsync($"/api/payments/orders/{orderId}/verify", new
        {
            razorpayOrderId = gatewayOrderId,
            razorpayPaymentId = "pay_1",
            razorpaySignature = FakePaymentGateway.Sign($"{gatewayOrderId}|pay_1")
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(OrderStatus.Paid, (await TestData.GetOrderAsync(customer, orderId)).Status);
    }

    [Fact]
    public async Task Verify_WithBadSignature_Returns400_AndOrderStaysPending()
    {
        var (customer, orderId, gatewayOrderId) = await PendingOrderWithPaymentAsync();

        var response = await customer.PostAsJsonAsync($"/api/payments/orders/{orderId}/verify", new
        {
            razorpayOrderId = gatewayOrderId,
            razorpayPaymentId = "pay_1",
            razorpaySignature = "forged"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(OrderStatus.Pending, (await TestData.GetOrderAsync(customer, orderId)).Status);
    }

    [Fact]
    public async Task Webhook_DeliveredTwice_StillEndsPaid_AndBothReturn200()
    {
        var (customer, orderId, gatewayOrderId) = await PendingOrderWithPaymentAsync();
        var anonymous = factory.CreateClient();

        var first = await SendWebhookAsync(anonymous, gatewayOrderId, "VALID");
        var second = await SendWebhookAsync(anonymous, gatewayOrderId, "VALID");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(OrderStatus.Paid, (await TestData.GetOrderAsync(customer, orderId)).Status);
    }

    [Fact]
    public async Task Webhook_WithBadSignature_Returns400_AndOrderStaysPending()
    {
        var (customer, orderId, gatewayOrderId) = await PendingOrderWithPaymentAsync();

        var response = await SendWebhookAsync(factory.CreateClient(), gatewayOrderId, "forged");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(OrderStatus.Pending, (await TestData.GetOrderAsync(customer, orderId)).Status);
    }

    [Fact]
    public async Task StartPayment_ForSomeoneElsesOrder_Returns404()
    {
        var (_, orderId, _) = await PendingOrderWithPaymentAsync();
        var stranger = await factory.CreateCustomerClientAsync();

        var response = await stranger.PostAsync($"/api/payments/orders/{orderId}/start", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AdminStatusFlow_OnlyAllowsPendingToPaidToShipped()
    {
        var (customer, orderId, _) = await PendingOrderWithPaymentAsync();
        var admin = await factory.CreateAdminClientAsync();

        var skip = await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Shipped" });
        var paid = await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Paid" });
        var shipped = await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Shipped" });
        var again = await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Paid" });

        Assert.Equal(HttpStatusCode.Conflict, skip.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, paid.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, shipped.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(OrderStatus.Shipped, (await TestData.GetOrderAsync(customer, orderId)).Status);
    }
}