using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Web.Controllers;

public class CheckoutController : Controller
{
    private readonly ICartService _cart;
    private readonly AppDbContext _db;
    private readonly IPaymentService? _payment;
    private readonly IStripeService? _stripe;

    public CheckoutController(ICartService cart, AppDbContext db, IPaymentService? payment = null, IStripeService? stripe = null)
    { _cart = cart; _db = db; _payment = payment; _stripe = stripe; }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!(User?.Identity?.IsAuthenticated ?? false))
        {
            TempData["Notice"] = "Veuillez vous connecter pour payer.";
            var loginReturnUrl = Url.Action(nameof(Index), "Checkout") ?? "/Checkout";
            return Redirect($"/Identity/Account/Login?returnUrl={Uri.EscapeDataString(loginReturnUrl)}");
        }

        var cart = await _cart.GetAsync();
        if (!cart.Items.Any()) return RedirectToAction("Index", "Cart");
        return View(new Order());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(Order model)
    {
        if (!(User?.Identity?.IsAuthenticated ?? false))
        {
            TempData["Notice"] = "Veuillez vous connecter pour payer.";
            var loginReturnUrl = Url.Action(nameof(Index), "Checkout") ?? "/Checkout";
            return Redirect($"/Identity/Account/Login?returnUrl={Uri.EscapeDataString(loginReturnUrl)}");
        }

        var cart = await _cart.GetAsync();
        if (!cart.Items.Any())
            ModelState.AddModelError(string.Empty, "Votre panier est vide.");

        if (!ModelState.IsValid) return View(model);

        // If Stripe is configured, redirect to Checkout Session
        if (_stripe != null)
        {
            var items = cart.Items.Select(i => (i.Name, (long)(i.UnitPrice * 100), (long)i.Quantity));
            var successUrl = Url.ActionLink("Confirmation", "Checkout", null, Request.Scheme)!;
            var cancelUrl = Url.ActionLink("Index", "Cart", null, Request.Scheme)!;
            var url = await _stripe.CreateCheckoutSessionAsync(items, successUrl, cancelUrl);
            return Redirect(url);
        }

        // Simulate payment
        var ok = await (_payment?.ChargeAsync("mock-token", cart.Total) ?? Task.FromResult(true));
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, "Paiement refusé.");
            return View(model);
        }

        // Stock check and decrement (transaction only for relational providers)
        var providerName = _db.Database.ProviderName;
        var useTransaction = !(providerName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? false);
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? trx = null;
        if (useTransaction)
        {
            trx = await _db.Database.BeginTransactionAsync();
        }
        foreach (var ci in cart.Items)
        {
            if (ci.VariantId.HasValue)
            {
                var variant = await _db.ProductVariants.FirstOrDefaultAsync(v => v.Id == ci.VariantId.Value);
                if (variant == null || variant.StockQuantity < ci.Quantity)
                {
                    ModelState.AddModelError(string.Empty, $"Stock insuffisant pour {ci.Name} {ci.Size}/{ci.Color}.");
                    return View(model);
                }
            }
            else
            {
                var prod = await _db.Products.FirstOrDefaultAsync(p => p.Id == ci.ProductId);
                if (prod == null || prod.StockQuantity < ci.Quantity)
                {
                    ModelState.AddModelError(string.Empty, $"Stock insuffisant pour {ci.Name}.");
                    return View(model);
                }
            }
        }

        var order = new Order
        {
            UserId = User?.Identity?.Name ?? string.Empty,
            CustomerName = model.CustomerName,
            Email = model.Email,
            Address = model.Address,
            City = model.City,
            Country = model.Country,
            Total = cart.Total,
        };
        foreach (var item in cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                VariantId = item.VariantId,
                Size = item.Size,
                Color = item.Color,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            });
            if (item.VariantId.HasValue)
            {
                var variant = await _db.ProductVariants.FirstAsync(v => v.Id == item.VariantId.Value);
                variant.StockQuantity -= item.Quantity;
            }
            else
            {
                var prod = await _db.Products.FirstAsync(p => p.Id == item.ProductId);
                prod.StockQuantity -= item.Quantity;
            }
        }
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        if (trx != null)
        {
            await trx.CommitAsync();
            await trx.DisposeAsync();
        }
        await _cart.ClearAsync();
        return RedirectToAction(nameof(Confirmation), new { id = order.Id });
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var order = await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();
        return View(order);
    }
}

