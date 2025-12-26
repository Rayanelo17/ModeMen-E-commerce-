namespace ModeMen.Web.Services;

public interface IPaymentService
{
    Task<bool> ChargeAsync(string cardToken, decimal amount, CancellationToken ct = default);
}

public class FakePaymentService : IPaymentService
{
    public Task<bool> ChargeAsync(string cardToken, decimal amount, CancellationToken ct = default)
    {
        // Always succeed after slight delay to simulate gateway
        return Task.FromResult(true);
    }
}

