namespace ModeMen.Domain.Entities;

using System.ComponentModel.DataAnnotations;

public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty; // optional link to Identity user
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Simple shipping/contact info
    [Required, MaxLength(200)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string PaymentMethod { get; set; } = "CashOnDelivery"; // Default


    [Range(0, 999999999)]
    public decimal Total { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

