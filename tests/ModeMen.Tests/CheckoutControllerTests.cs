using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Web.Controllers;
using ModeMen.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class CheckoutControllerTests
{
    [Fact]
    public async Task Creates_Order_And_Decrements_Stock_On_Fake_Payment()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase("checkout-test").Options;
        await using var db = new AppDbContext(options);
        var cat = new Category { Name = "Cat" };
        db.Categories.Add(cat);
        var p = new Product { Name = "P", Category = cat, Price = 10, StockQuantity = 3 };
        db.Products.Add(p);
        await db.SaveChangesAsync();

        var http = new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext() };
        http.HttpContext!.Session = new TestSession();
        var cartSvc = new SessionCartService(http, db);
        await cartSvc.AddAsync(p.Id, 2);

        var payment = new Mock<IPaymentService>();
        payment.Setup(x => x.ChargeAsync(It.IsAny<string>(), It.IsAny<decimal>(), default)).ReturnsAsync(true);

        var controller = new CheckoutController(cartSvc, db, payment.Object, null);

        // Simulate authenticated user (otherwise controller will redirect to login)
        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        httpContext.User = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity(
                new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, "user-1") },
                authenticationType: "TestAuth"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var order = new Order { CustomerName = "John Doe", Email = "j@d.com", Address = "A", City = "C", Country = "X" };
        var result = await controller.Index(order);
        Assert.IsType<RedirectToActionResult>(result);
        var savedOrder = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync();
        Assert.NotNull(savedOrder);
        Assert.Single(savedOrder!.Items);
        Assert.Equal(1, savedOrder.Items.Single().ProductId);
        var prod = await db.Products.FirstAsync();
        Assert.Equal(1, prod.StockQuantity); // 3 - 2
    }
}


