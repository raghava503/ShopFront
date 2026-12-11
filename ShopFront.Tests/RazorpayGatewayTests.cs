using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using ShopFront.Api.Services;

namespace ShopFront.Tests;

public class RazorpayGatewayTests
{
    private const string KeySecret = "test-key-secret";
    private const string WebhookSecret = "test-webhook-secret";

    private static RazorpayGateway CreateGateway() => new(new HttpClient(),
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Razorpay:KeyId"] = "rzp_test_x",
            ["Razorpay:KeySecret"] = KeySecret,
            ["Razorpay:WebhookSecret"] = WebhookSecret
        }).Build());

    private static string Hmac(string data, string secret) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(data)));

    [Fact]
    public void VerifyPaymentSignature_ValidSignature_ReturnsTrue()
    {
        var signature = Hmac("order_1|pay_1", KeySecret);

        Assert.True(CreateGateway().VerifyPaymentSignature("order_1", "pay_1", signature));
    }

    [Fact]
    public void VerifyPaymentSignature_TamperedPaymentId_ReturnsFalse()
    {
        var signature = Hmac("order_1|pay_1", KeySecret);

        Assert.False(CreateGateway().VerifyPaymentSignature("order_1", "pay_2", signature));
    }

    [Fact]
    public void VerifyPaymentSignature_SignedWithWrongSecret_ReturnsFalse()
    {
        var signature = Hmac("order_1|pay_1", "some-other-secret");

        Assert.False(CreateGateway().VerifyPaymentSignature("order_1", "pay_1", signature));
    }

    [Fact]
    public void VerifyWebhookSignature_UsesTheWebhookSecret()
    {
        var body = "{\"event\":\"payment.captured\"}";

        Assert.True(CreateGateway().VerifyWebhookSignature(body, Hmac(body, WebhookSecret)));
        Assert.False(CreateGateway().VerifyWebhookSignature(body, Hmac(body, KeySecret)));
    }
}