using ModeMen.Web.Controllers;
using ModeMen.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;
using Xunit;

public class CartControllerAuthFlowTests
{
    [Fact]
    public async Task Add_When_Unauthenticated_Stores_PendingAdd_And_Redirects_To_Login()
    {
        var cart = new Mock<ICartService>(MockBehavior.Strict);
        var controller = new CartController(cart.Object);

        var httpContext = new DefaultHttpContext();
        httpContext.Session = new TestSession();
        // Unauthenticated user by default
        httpContext.Request.Headers.Referer = "/Catalog/Details/123";

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Url.Action is used to build returnUrl; set a predictable value
        controller.Url = new FixedUrlHelper("/Cart/ResumeAdd");

        var result = await controller.Add(productId: 123, quantity: 2);

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.StartsWith("/Identity/Account/Login?returnUrl=", redirect.Url);

        // Ensure payload was stored in session
        var pendingJson = httpContext.Session.GetString("cart:pending-add");
        Assert.False(string.IsNullOrWhiteSpace(pendingJson));
        Assert.Contains("\"ReturnUrl\":\"/Catalog/Details/123\"", pendingJson);

        // Ensure cart service was not called before authentication
        cart.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ResumeAdd_When_PendingAdd_Exists_Adds_To_Cart_And_Clears_Payload()
    {
        var cart = new Mock<ICartService>();
        cart.Setup(x => x.AddAsync(123, 2, null)).Returns(Task.CompletedTask);
        cart.Setup(x => x.GetAsync()).ReturnsAsync(new Cart { Items = { new CartItem { ProductId = 123, Quantity = 2 } } });

        var controller = new CartController(cart.Object);
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new TestSession();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Seed the pending payload (must match the record shape expected by CartController)
        httpContext.Session.SetString(
            "cart:pending-add",
            "{\"ProductId\":123,\"Quantity\":2,\"VariantId\":null,\"ReturnUrl\":\"/Catalog/Details/123\"}");

        // Provide TempData and a URL helper able to validate local urls
        controller.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(
            httpContext,
            Mock.Of<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider>());
        controller.Url = new FixedUrlHelper("/Cart/ResumeAdd");

        var result = await controller.ResumeAdd();

        var redirect = Assert.IsType<LocalRedirectResult>(result);
        Assert.Equal("/Catalog/Details/123", redirect.Url);

        cart.Verify(x => x.AddAsync(123, 2, null), Times.Once);
        cart.Verify(x => x.GetAsync(), Times.Once);
        Assert.True(string.IsNullOrWhiteSpace(httpContext.Session.GetString("cart:pending-add")));
        Assert.Equal("Article ajouté au panier.", controller.TempData["CartMessage"] as string);
    }

    private sealed class FixedUrlHelper : IUrlHelper
    {
        private readonly string _url;
        public FixedUrlHelper(string url) => _url = url;

        public ActionContext ActionContext => new();

        public string? Action(UrlActionContext actionContext) => _url;
        public string? Content(string contentPath) => contentPath;
        public bool IsLocalUrl(string url) => true;
        public string? Link(string routeName, object? values) => _url;
        public string? RouteUrl(UrlRouteContext routeContext) => _url;
    }
}

