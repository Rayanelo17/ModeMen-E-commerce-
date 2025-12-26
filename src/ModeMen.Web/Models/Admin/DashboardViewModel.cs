namespace ModeMen.Web.Models.Admin;

using ModeMen.Domain.Entities;

public class DashboardViewModel
{
    public int ProductsCount { get; set; }
    public int CategoriesCount { get; set; }
    public int OrdersCount { get; set; }
    public int LowStockCount { get; set; }

    public List<RecentOrderVm> RecentOrders { get; set; } = new();
}

public class RecentOrderVm
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public DateTime CreatedAt { get; set; }
}
