using System.Text.Json;
using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Web.Services;

public interface ICartService
{
    Task<Cart> GetAsync();
    Task AddAsync(int productId, int quantity = 1, int? variantId = null);
    Task RemoveAsync(int productId, int? variantId = null);
    Task ClearAsync();
}

public class SessionCartService : ICartService
{
    // IMPORTANT: we key carts by authenticated user id to avoid leaking carts
    // across different logins on the same browser/session.
    private const string CartKeyPrefix = "cart";
    private const string AnonKey = "cart:anon-id";
    private const string MergedAnonIdPrefix = "cart:merged-anon-id:u:";

    private readonly IHttpContextAccessor _http;
    private readonly AppDbContext _db;
    public SessionCartService(IHttpContextAccessor http, AppDbContext db)
    {
        _http = http; _db = db;
    }

    private static string UserCartKey(string userId) => $"{CartKeyPrefix}:u:{userId}";
    private static string AnonCartKey(string anonId) => $"{CartKeyPrefix}:a:{anonId}";

    private string? GetUserId()
        => _http.HttpContext!.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    private string GetOrCreateAnonId(ISession session)
    {
        var anonId = session.GetString(AnonKey);
        if (string.IsNullOrWhiteSpace(anonId))
        {
            anonId = Guid.NewGuid().ToString("N");
            session.SetString(AnonKey, anonId);
        }
        return anonId;
    }

    private string GetCartSessionKey(ISession session)
    {
        var userId = GetUserId();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            return UserCartKey(userId);
        }

        // Anonymous user: keep a stable id per session so each browser/session has its own cart.
        var anonId = GetOrCreateAnonId(session);
        return AnonCartKey(anonId);
    }

    private Cart ReadCart(ISession session, string key)
    {
        var json = session.GetString(key);
        if (string.IsNullOrEmpty(json)) return new Cart();
        return JsonSerializer.Deserialize<Cart>(json) ?? new Cart();
    }

    private void WriteCart(ISession session, string key, Cart cart)
        => session.SetString(key, JsonSerializer.Serialize(cart));

    private async Task EnsureAnonCartMergedIntoUserCartAsync(ISession session, string userId)
    {
        var anonId = session.GetString(AnonKey);
        if (string.IsNullOrWhiteSpace(anonId)) return; // nothing to merge

        var mergedAnonIdKey = MergedAnonIdPrefix + userId;
        var lastMergedAnonId = session.GetString(mergedAnonIdKey);
        if (string.Equals(lastMergedAnonId, anonId, StringComparison.Ordinal)) return; // already merged for this anonId

        var anonKey = AnonCartKey(anonId);
        var anonJson = session.GetString(anonKey);
        if (string.IsNullOrWhiteSpace(anonJson))
        {
            session.SetString(mergedAnonIdKey, anonId);
            return;
        }

        var userKey = UserCartKey(userId);
        var userCart = ReadCart(session, userKey);
        var anonCart = JsonSerializer.Deserialize<Cart>(anonJson) ?? new Cart();

        // Merge line-by-line, respecting stock using existing product logic.
        foreach (var item in anonCart.Items)
        {
            await AddToCartObjectAsync(userCart, item.ProductId, item.Quantity, item.VariantId);
        }

        WriteCart(session, userKey, userCart);
        session.Remove(anonKey);
        session.SetString(mergedAnonIdKey, anonId);
    }

    private async Task AddToCartObjectAsync(Cart cart, int productId, int quantity, int? variantId)
    {
        if (quantity == 0) return;

        var p = await _db.Products.AsNoTracking().Include(x => x.Variants).Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == productId);
        if (p == null) return;

        // If the product has variants, variantId must always be provided.
        var variants = p.Variants?.ToList() ?? new List<ProductVariant>();
        bool hasVariants = variants.Count > 0;
        if (hasVariants && !variantId.HasValue) return;

        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId && i.VariantId == variantId);

        int stock = p.StockQuantity;
        decimal price = p.Price;
        string? size = null;
        string? color = null;
        int? varId = null;

        if (variantId.HasValue)
        {
            var v = variants.FirstOrDefault(v => v.Id == variantId.Value);
            if (v == null) return;
            stock = v.StockQuantity;
            price = v.PriceOverride ?? p.Price;
            size = v.Size;
            color = v.Color;
            varId = v.Id;
        }

        int current = item?.Quantity ?? 0;
        int desired = current + quantity;
        if (desired < 0) desired = 0;
        if (desired > stock) desired = stock;

        string? imageUrl = null;
        var img = p.Images?.OrderBy(x => x.SortOrder).FirstOrDefault();
        if (img != null)
        {
            imageUrl = img.Url.Replace("\\", "/");
            if (!imageUrl.StartsWith("/") && !imageUrl.StartsWith("http")) imageUrl = "/" + imageUrl;
        }

        if (item == null)
        {
            if (desired > 0)
                cart.Items.Add(new CartItem { 
                    ProductId = p.Id, 
                    VariantId = varId, 
                    Name = p.Name, 
                    Size = size, 
                    Color = color, 
                    ImageUrl = imageUrl,
                    UnitPrice = price, 
                    Quantity = desired 
                });
        }
        else
        {
            if (desired == 0) cart.Items.Remove(item); else item.Quantity = desired;
        }
    }

    public async Task<Cart> GetAsync()
    {
        var session = _http.HttpContext!.Session;

        // If user just logged in, merge any existing anonymous cart into the user cart.
        var userId = GetUserId();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await EnsureAnonCartMergedIntoUserCartAsync(session, userId);
        }

        var key = GetCartSessionKey(session);
        return ReadCart(session, key);
    }

    private void Save(Cart cart)
    {
        var session = _http.HttpContext!.Session;
        var key = GetCartSessionKey(session);
        session.SetString(key, JsonSerializer.Serialize(cart));
    }

    public async Task AddAsync(int productId, int quantity = 1, int? variantId = null)
    {
        if (quantity == 0) return;

        // Ensure merge happens before adding if user is authenticated.
        var session = _http.HttpContext!.Session;
        var userId = GetUserId();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await EnsureAnonCartMergedIntoUserCartAsync(session, userId);
        }

        var cart = await GetAsync();
        await AddToCartObjectAsync(cart, productId, quantity, variantId);
        Save(cart);
    }

    public async Task RemoveAsync(int productId, int? variantId = null)
    {
        var cart = await GetAsync();
        cart.Items.RemoveAll(i => i.ProductId == productId && i.VariantId == variantId);
        Save(cart);
    }

    public Task ClearAsync()
    {
        var session = _http.HttpContext!.Session;
        var key = GetCartSessionKey(session);
        session.Remove(key);
        return Task.CompletedTask;
    }
}

