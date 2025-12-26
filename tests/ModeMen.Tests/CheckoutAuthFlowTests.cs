using ModeMen.Infrastructure.Data;
using ModeMen.Web.Controllers;
using ModeMen.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class CheckoutAuthFlowTests
{
    [Fact]
    public async Task Checkout_Get_When_Unauthenticated_Redirects_To_Login_And_Sets_Notice()
    {
        // Db is required by controller but shouldn't be used before auth
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("checkout-auth-flow")
            .Options;
        await using var db = new AppDbContext(options);

        var cart = new Mock<ICartService>(MockBehavior.Strict);

        var controller = new CheckoutController(cart.Object, db, payment: null, stripe: null);

        var httpContext = new DefaultHttpContext();
        httpContext.Session = new TestSession();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        controller.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(
            httpContext,
            Mock.Of<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider>());

        // Url.Action is used to build returnUrl
        controller.Url = new FixedUrlHelper("/Checkout");

        var result = await controller.Index();

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.StartsWith("/Identity/Account/Login?returnUrl=", redirect.Url);
        Assert.Contains("%2FCheckout", redirect.Url); // encoded /Checkout
        Assert.Equal("Veuillez vous connecter pour payer.", controller.TempData["Notice"] as string);

        cart.VerifyNoOtherCalls();
    }

    private sealed class FixedUrlHelper : IUrlHelper
    {
        private readonly string _url;
        public FixedUrlHelper(string url) => _url = url;

        public ActionContext ActionContext => new();

        public string? Action(UrlActionContext actionContext) => _url;
        public string? Content(string? contentPath) => contentPath;
        public bool IsLocalUrl(string? url) => true;
        public string? Link(string? routeName, object? values) => _url;
        public string? RouteUrl(UrlRouteContext routeContext) => _url;
    }
}

