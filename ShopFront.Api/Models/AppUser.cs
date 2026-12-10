using Microsoft.AspNetCore.Identity;

namespace ShopFront.Api.Models;
public class AppUser : IdentityUser
{
    public string FullName { get; set; } ="";
    
}