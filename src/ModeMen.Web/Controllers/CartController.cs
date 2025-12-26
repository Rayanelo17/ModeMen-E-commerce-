using ModeMen.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ModeMen.Web.Controllers;

public class CartController : Controller
{
    private const string PendingAddKey = "cart:pending-add";

    private readonly ICartService _cart;
    public CartController(ICartService cart) => _cart = cart;

    public async Task<IActionResult> Index() => View(await _cart.GetAsync());

    // After authentication (ReturnUrl), we come back here to actually perform the add.
    [HttpGet]
    public async Task<IActionResult> ResumeAdd()
    {
        var json = HttpContext.Session.GetString(PendingAddKey);
        if (!string.IsNullOrWhiteSpace(json))
        {
            HttpContext.Session.Remove(PendingAddKey);
            var pending = System.Text.Json.JsonSerializer.Deserialize<PendingAddToCart>(json);
            if (pending != null)
            {
                await _cart.AddAsync(pending.ProductId, pending.Quantity, pending.VariantId);

                // Only show success message if item is actually present after the operation.
                var cart = await _cart.GetAsync();
                var exists = cart.Items.Any(i => i.ProductId == pending.ProductId && i.VariantId == pending.VariantId);
                TempData[exists ? "CartMessage" : "Notice"] = exists
                    ? "Article ajouté au panier."
                    : "Impossible d'ajouter l'article au panier (stock indisponible ou variante requise).";

                if (!string.IsNullOrWhiteSpace(pending.ReturnUrl) && Url.IsLocalUrl(pending.ReturnUrl))
                {
                    return LocalRedirect(pending.ReturnUrl);
                }
            }
        }

        // Fallback
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        int? variantId = null;
        if (Request.HasFormContentType && int.TryParse(Request.Form["variantId"], out var vId)) variantId = vId;

        // If user is not authenticated, force login first, then resume add.
        if (!(User?.Identity?.IsAuthenticated ?? false))
        {
            // Where to return after login+add: try Referer first, otherwise go to catalog.
            var returnAfterAdd = Request.Headers.Referer.ToString();
            if (string.IsNullOrWhiteSpace(returnAfterAdd))
            {
                returnAfterAdd = Url.Action("Index", "Catalog") ?? "/";
            }

            var payload = new PendingAddToCart(productId, quantity, variantId, returnAfterAdd);
            HttpContext.Session.SetString(PendingAddKey, System.Text.Json.JsonSerializer.Serialize(payload));

            // Redirect to Identity login with returnUrl back to ResumeAdd
            var loginReturnUrl = Url.Action(nameof(ResumeAdd), "Cart");
            return Redirect($"/Identity/Account/Login?returnUrl={Uri.EscapeDataString(loginReturnUrl ?? "/Cart/ResumeAdd")}");
        }

        await _cart.AddAsync(productId, quantity, variantId);

        // Set feedback message based on whether the line exists after add.
        var cart = await _cart.GetAsync();
        var exists = cart.Items.Any(i => i.ProductId == productId && i.VariantId == variantId);
        TempData[exists ? "CartMessage" : "Notice"] = exists
            ? "Article ajouté au panier."
            : "Impossible d'ajouter l'article au panier (stock indisponible ou variante requise).";

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId, int? variantId)
    {
        await _cart.RemoveAsync(productId, variantId);
        return RedirectToAction("Index");
    }

    private sealed record PendingAddToCart(int ProductId, int Quantity, int? VariantId, string? ReturnUrl);
}

