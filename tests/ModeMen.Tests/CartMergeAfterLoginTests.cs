using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class CartMergeAfterLoginTests
{
    private async Task<AppDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        var cat = new Category { Name = "Cat" };
        db.Categories.Add(cat);
        db.Products.Add(new Product { Name = "P", Category = cat, Price = 10, StockQuantity = 5 });
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task Anonymous_Cart_Is_Merged_Into_User_Cart_On_Login()
    {
        await using var db = await CreateDbAsync();
        var session = new TestSession();
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        http.HttpContext!.Session = session;

        var cartSvc = new SessionCartService(http, db);

        // Anonymous adds item
        await cartSvc.AddAsync(1, 2);
        var anonCart = await cartSvc.GetAsync();
        Assert.Single(anonCart.Items);
        Assert.Equal(2, anonCart.Items[0].Quantity);

        // User logs in on same session
        http.HttpContext.User = BuildUser("user-1");

        // First read after login should merge
        var userCart = await cartSvc.GetAsync();
        Assert.Single(userCart.Items);
        Assert.Equal(2, userCart.Items[0].Quantity);
    }

    private static System.Security.Claims.ClaimsPrincipal BuildUser(string userId)
    {
        var identity = new System.Security.Claims.ClaimsIdentity(
            new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, userId) },
            authenticationType: "TestAuth");
        return new System.Security.Claims.ClaimsPrincipal(identity);
    }
}

