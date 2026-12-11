namespace ShopFront.Api.Services;

public interface IPaymentGateway
{
    string KeyId { get; }
    Task<string> CreateOrderAsync(long amountPaise, string receipt);
    bool VerifyPaymentSignature(string gatewayOrderId, string paymentId, string signature);
    bool VerifyWebhookSignature(string body, string signature);
}