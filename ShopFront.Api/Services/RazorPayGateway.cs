using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ShopFront.Api.Services;

public class RazorpayGateway(HttpClient http, IConfiguration config) : IPaymentGateway
{
    public string KeyId => config["Razorpay:KeyId"]
        ?? throw new InvalidOperationException("Razorpay:KeyId is not configured.");

    private string KeySecret => config["Razorpay:KeySecret"]
        ?? throw new InvalidOperationException("Razorpay:KeySecret is not configured.");

    public async Task<string> CreateOrderAsync(long amountPaise, string receipt)
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{KeyId}:{KeySecret}"));

        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/orders")
        {
            Content = JsonContent.Create(new { amount = amountPaise, currency = "INR", receipt })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetString()!;
    }

    public bool VerifyPaymentSignature(string gatewayOrderId, string paymentId, string signature) =>
        IsValid($"{gatewayOrderId}|{paymentId}", signature, KeySecret);

    public bool VerifyWebhookSignature(string body, string signature) =>
        IsValid(body, signature, config["Razorpay:WebhookSecret"]
            ?? throw new InvalidOperationException("Razorpay:WebhookSecret is not configured."));

    private static bool IsValid(string payload, string signature, string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
        var expected = Convert.ToHexStringLower(hash);

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature.ToLowerInvariant()));
    }
}