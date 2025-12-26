using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class CatalogPagingTests
{
    private async Task<AppDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        var cat = new Category { Name = "Cat" };
        db.Categories.Add(cat);
        for (int i = 1; i <= 30; i++)
        {
            db.Products.Add(new Product { Name = $"P{i:00}", Category = cat, Price = i });
        }
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task Paged_Sorts_By_Name_Asc()
    {
        await using var db = await CreateDbAsync();
        var svc = new CatalogService(db);
        var res = await svc.GetProductsPagedAsync(null, null, "name", "asc", 2, 10);
        Assert.Equal(30, res.TotalCount);
        Assert.Equal(10, res.Items.Count);
        Assert.Equal("P11", res.Items.First().Name);
        Assert.Equal("P20", res.Items.Last().Name);
    }

    [Fact]
    public async Task Paged_Sorts_By_Price_Desc()
    {
        await using var db = await CreateDbAsync();
        var svc = new CatalogService(db);
        var res = await svc.GetProductsPagedAsync(null, null, "price", "desc", 1, 5);
        Assert.Equal(30, res.TotalCount);
        Assert.Equal(5, res.Items.Count);
        Assert.Equal(30, res.Items.First().Price);
        Assert.Equal(26, res.Items.Last().Price);
    }
}

