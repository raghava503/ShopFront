using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFront.Api.Data;
using ShopFront.Api.Dtos;
using ShopFront.Api.Extensions;
using ShopFront.Api.Models;
using ShopFront.Api.Services;

namespace ShopFront.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController(AppDb db, IPaymentGateway gateway) : ControllerBase
{
    [Authorize]
    [HttpPost("orders/{orderId:int}/start")]
    public async Task<ActionResult<PaymentStartResponse>> Start(int orderId)
    {
        var userId = User.GetUserId();
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null) return NotFound();

        if (order.Status != OrderStatus.Pending)
            return Problem(title: "Order is not awaiting payment", statusCode: StatusCodes.Status409Conflict);

        if (order.GatewayOrderId is null)
        {
            try
            {
                order.GatewayOrderId = await gateway.CreateOrderAsync(order.TotalPaise, $"order_{order.Id}");
            }
            catch (HttpRequestException)
            {
                return Problem(title: "Payment provider unavailable", statusCode: StatusCodes.Status502BadGateway);
            }
            await db.SaveChangesAsync();
        }

        return new PaymentStartResponse(gateway.KeyId, order.GatewayOrderId, order.TotalPaise, "INR");
    }

    [Authorize]
    [HttpPost("orders/{orderId:int}/verify")]
    public async Task<IActionResult> Verify(int orderId, VerifyPaymentRequest request)
    {
        var userId = User.GetUserId();
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null) return NotFound();

        if (order.GatewayOrderId != request.RazorpayOrderId ||
            !gateway.VerifyPaymentSignature(request.RazorpayOrderId, request.RazorpayPaymentId, request.RazorpaySignature))
            return Problem(title: "Payment verification failed", statusCode: StatusCodes.Status400BadRequest);

        await ConfirmPaidAsync(order, request.RazorpayPaymentId);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook()
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        var signature = Request.Headers["X-Razorpay-Signature"].ToString();

        if (string.IsNullOrEmpty(signature) || !gateway.VerifyWebhookSignature(body, signature))
            return Problem(title: "Invalid signature", statusCode: StatusCodes.Status400BadRequest);

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        var eventName = root.GetProperty("event").GetString();
        if (eventName is not ("payment.captured" or "order.paid"))
            return Ok();   // an event we do not care about

        var payment = root.GetProperty("payload").GetProperty("payment").GetProperty("entity");
        var gatewayOrderId = payment.GetProperty("order_id").GetString();
        var paymentId = payment.GetProperty("id").GetString();

        var order = await db.Orders.FirstOrDefaultAsync(o => o.GatewayOrderId == gatewayOrderId);
        if (order is not null) await ConfirmPaidAsync(order, paymentId!);

        return Ok();   // always 200 for a valid signature, so Razorpay does not keep retrying
    }

    private async Task ConfirmPaidAsync(Order order, string paymentId)
    {
        if (order.Status != OrderStatus.Pending) return;   // already paid: nothing to do

        order.MoveTo(OrderStatus.Paid);
        order.PaymentId = paymentId;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // The webhook and the browser confirmed at the same moment; the other one won.
        }
    }
}