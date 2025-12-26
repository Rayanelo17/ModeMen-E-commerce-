using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Xunit;

public class CartAndCheckoutTests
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
    public async Task Cart_Respects_Stock_On_Add()
    {
        await using var db = await CreateDbAsync();
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        http.HttpContext!.Session = new TestSession();
        var cart = new SessionCartService(http, db);
        await cart.AddAsync(1, 10); // exceeds stock 5
        var c = await cart.GetAsync();
        Assert.Equal(5, c.Items.Single().Quantity);
    }

    [Fact]
    public async Task Cart_Is_Isolated_Per_Authenticated_User_Even_With_Same_Session()
    {
        await using var db = await CreateDbAsync();
        var session = new TestSession();
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        http.HttpContext!.Session = session;

        var cart = new SessionCartService(http, db);

        // User 1 adds item
        http.HttpContext.User = BuildUser("user-1");
        await cart.AddAsync(1, 1);
        var c1 = await cart.GetAsync();
        Assert.Single(c1.Items);

        // Same browser/session but different logged-in user should not see user-1 cart
        http.HttpContext.User = BuildUser("user-2");
        var c2 = await cart.GetAsync();
        Assert.Empty(c2.Items);

        await cart.AddAsync(1, 1);
        c2 = await cart.GetAsync();
        Assert.Single(c2.Items);

        // Switching back to user-1 still has its own cart
        http.HttpContext.User = BuildUser("user-1");
        c1 = await cart.GetAsync();
        Assert.Single(c1.Items);
    }

    private static System.Security.Claims.ClaimsPrincipal BuildUser(string userId)
    {
        var identity = new System.Security.Claims.ClaimsIdentity(
            new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, userId) },
            authenticationType: "TestAuth");
        return new System.Security.Claims.ClaimsPrincipal(identity);
    }
}

// Minimal fake session for tests
public class TestSession : ISession
{
    private readonly Dictionary<string, byte[]> _store = new();
    public IEnumerable<string> Keys => _store.Keys;
    public string Id => "test";
    public bool IsAvailable => true;
    public void Clear() => _store.Clear();
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Remove(string key) => _store.Remove(key);
    public void Set(string key, byte[] value) => _store[key] = value;
    public bool TryGetValue(string key, out byte[] value) => _store.TryGetValue(key, out value!);
}

