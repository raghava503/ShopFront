using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ShopFront.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? throw new InvalidOperationException("Token has no subject claim.");
}