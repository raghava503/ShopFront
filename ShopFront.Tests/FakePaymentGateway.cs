using ShopFront.Api.Services;

namespace ShopFront.Tests;

public class FakePaymentGateway : IPaymentGateway
{
    private int _counter;

    public string KeyId => "rzp_test_fake";

    public static string Sign(string payload) => $"valid:{payload}";

    public Task<string> CreateOrderAsync(long amountPaise, string receipt) =>
        Task.FromResult($"order_fake_{Interlocked.Increment(ref _counter)}");

    public bool VerifyPaymentSignature(string gatewayOrderId, string paymentId, string signature) =>
        signature == Sign($"{gatewayOrderId}|{paymentId}");

    public bool VerifyWebhookSignature(string body, string signature) =>
        signature == Sign(body);
}