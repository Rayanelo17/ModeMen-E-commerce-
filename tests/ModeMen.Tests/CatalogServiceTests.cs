using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class CatalogServiceTests
{
    [Fact]
    public async Task Filters_By_Category_And_Search()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("test-db")
            .Options;
        await using var db = new AppDbContext(options);

        var c1 = new Category { Name = "Cat1" };
        var c2 = new Category { Name = "Cat2" };
        db.Categories.AddRange(c1, c2);
        db.Products.AddRange(
            new Product { Name = "Phone", Category = c1, Price = 100 },
            new Product { Name = "Case", Category = c1, Price = 10 },
            new Product { Name = "Laptop", Category = c2, Price = 1000 }
        );
        await db.SaveChangesAsync();

        var svc = new CatalogService(db);
        var res1 = await svc.GetProductsAsync(c1.Id, null);
        Assert.All(res1, p => Assert.Equal(c1.Id, p.CategoryId));

        var res2 = await svc.GetProductsAsync(null, "Lap");
        Assert.Single(res2);
        Assert.Equal("Laptop", res2[0].Name);
    }
}

