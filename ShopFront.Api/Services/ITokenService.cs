using ShopFront.Api.Models;

namespace ShopFront.Api.Services;

public interface ITokenService
{
    string CreateToken(AppUser user, IList<string> roles);
}