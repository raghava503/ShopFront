using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopFront.Api.Models;

namespace ShopFront.Api.Data;

public static class DbSeeder
{
   public static async Task SeedAsync(IServiceProvider services)
{
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { AppRoles.Admin, AppRoles.Customer })
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));

    var config = services.GetRequiredService<IConfiguration>();
    var email = config["Seed:AdminEmail"];
    var password = config["Seed:AdminPassword"];
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
    {
        logger.LogWarning("Admin seeding skipped: Seed:AdminEmail or Seed:AdminPassword is not configured.");
        return;
    }

    var users = services.GetRequiredService<UserManager<AppUser>>();
    if (await users.FindByEmailAsync(email) is not null) return;

    var admin = new AppUser { UserName = email, Email = email, FullName = "Store Admin" };
    var result = await users.CreateAsync(admin, password);
    if (!result.Succeeded)
        throw new InvalidOperationException(
            "Admin seeding failed: " + string.Join("; ", result.Errors.Select(e => e.Description)));

    await users.AddToRoleAsync(admin, AppRoles.Admin);
    logger.LogInformation("Seeded admin account {Email}.", email);
}
   public static async Task SeedCatalogAsync(AppDb db)
    {
    if (await db.Categories.AnyAsync()) return;

    var books = new Category { Name = "Books" };
    var electronics = new Category { Name = "Electronics" };
    var home = new Category { Name = "Home" };

    db.Products.AddRange(
        new Product { Name = "C# Handbook", Description = "A practical guide to modern C#.", PricePaise = 59900, Stock = 25, Category = books },
        new Product { Name = "SQL Essentials", Description = "Queries, joins, and indexes.", PricePaise = 44900, Stock = 30, Category = books },
        new Product { Name = "Wireless Mouse", Description = "2.4 GHz, silent clicks.", PricePaise = 69900, Stock = 40, Category = electronics },
        new Product { Name = "USB-C Hub", Description = "6 ports with HDMI.", PricePaise = 149900, Stock = 15, Category = electronics },
        new Product { Name = "Mechanical Keyboard", Description = "Hot-swappable switches.", PricePaise = 349900, Stock = 10, Category = electronics },
        new Product { Name = "Desk Lamp", Description = "Dimmable LED lamp.", PricePaise = 89900, Stock = 20, Category = home },
        new Product { Name = "Steel Water Bottle", Description = "750 ml, keeps drinks cold.", PricePaise = 39900, Stock = 50, Category = home },
        new Product { Name = "Cushion Cover Set", Description = "Set of four cotton covers.", PricePaise = 59900, Stock = 35, Category = home });

    await db.SaveChangesAsync();
    } 
}