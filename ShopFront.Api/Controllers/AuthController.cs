using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShopFront.Api.Dtos;
using ShopFront.Api.Models;
using ShopFront.Api.Services;

namespace ShopFront.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(UserManager<AppUser> users, ITokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        if (await users.FindByEmailAsync(request.Email) is not null)
            return Problem(title: "Email already registered",
                           statusCode: StatusCodes.Status409Conflict);

        var user = new AppUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName
        };

        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }

        await users.AddToRoleAsync(user, AppRoles.Customer);
        return await BuildResponse(user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || !await users.CheckPasswordAsync(user, request.Password))
            return Unauthorized();

        return await BuildResponse(user);
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        Id = User.FindFirstValue(JwtRegisteredClaimNames.Sub),
        Email = User.FindFirstValue(JwtRegisteredClaimNames.Email),
        Roles = User.FindAll(AppRoles.ClaimType).Select(c => c.Value)
    });

    private async Task<AuthResponse> BuildResponse(AppUser user)
    {
        var roles = await users.GetRolesAsync(user);
        return new AuthResponse(tokens.CreateToken(user, roles), user.Email!, roles.ToArray());
    }
}