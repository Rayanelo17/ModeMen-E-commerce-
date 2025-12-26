using Stripe;
using Stripe.Checkout;

namespace ModeMen.Web.Services;

public interface IStripeService
{
    Task<string> CreateCheckoutSessionAsync(IEnumerable<(string Name, long UnitAmountCents, long Quantity)> items, string successUrl, string cancelUrl, CancellationToken ct = default);
}

public class StripeService : IStripeService
{
    public StripeService(IConfiguration config)
    {
        StripeConfiguration.ApiKey = config["Stripe:SecretKey"] ?? string.Empty;
    }

    public async Task<string> CreateCheckoutSessionAsync(IEnumerable<(string Name, long UnitAmountCents, long Quantity)> items, string successUrl, string cancelUrl, CancellationToken ct = default)
    {
        var options = new SessionCreateOptions
        {
            Mode = "payment",
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            LineItems = items.Select(i => new SessionLineItemOptions
            {
                Quantity = i.Quantity,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = "eur",
                    UnitAmount = i.UnitAmountCents,
                    ProductData = new SessionLineItemPriceDataProductDataOptions { Name = i.Name }
                }
            }).ToList()
        };
        var service = new SessionService();
        var session = await service.CreateAsync(options);
        return session.Url;
    }
}

