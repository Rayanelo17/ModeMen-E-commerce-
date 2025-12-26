using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class CartSingleVariantNoOptionsTests
{
    [Fact]
    public async Task Add_Product_With_Single_Variant_Without_SizeColor_Requires_VariantId()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);

        var cat = new Category { Name = "Cat" };
        var p = new Product { Name = "P", Category = cat, Price = 10, StockQuantity = 0 };
        p.Variants.Add(new ProductVariant { PriceOverride = 12, StockQuantity = 5, Size = "Standard", Color = "Standard" });
        db.Categories.Add(cat);
        db.Products.Add(p);
        await db.SaveChangesAsync();

        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        http.HttpContext!.Session = new TestSession();

        var cartSvc = new SessionCartService(http, db);

        // variantId is required when product has variants
        var onlyVariantId = p.Variants.Single().Id;
        await cartSvc.AddAsync(p.Id, 1, variantId: onlyVariantId);
        var cart = await cartSvc.GetAsync();

        Assert.Single(cart.Items);
        Assert.Equal(p.Id, cart.Items[0].ProductId);
        Assert.NotNull(cart.Items[0].VariantId);
        Assert.Equal(1, cart.Items[0].Quantity);
    }

    [Fact]
    public async Task Add_Product_With_Variants_Without_VariantId_Does_Not_Add_Item()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new AppDbContext(options);

        var cat = new Category { Name = "Cat" };
        var p = new Product { Name = "P", Category = cat, Price = 10, StockQuantity = 0 };
        p.Variants.Add(new ProductVariant { PriceOverride = 12, StockQuantity = 5, Size = "Standard", Color = "Standard" });
        db.Categories.Add(cat);
        db.Products.Add(p);
        await db.SaveChangesAsync();

        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        http.HttpContext!.Session = new TestSession();

        var cartSvc = new SessionCartService(http, db);

        await cartSvc.AddAsync(p.Id, 1, variantId: null);
        var cart = await cartSvc.GetAsync();

        Assert.Empty(cart.Items);
    }
}

