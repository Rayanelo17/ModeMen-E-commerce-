using System.ComponentModel.DataAnnotations;

namespace ModeMen.Domain.Entities;

public class VariantAttribute
{
    public int Id { get; set; }
    
    public int ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty; // e.g. "Matière"

    [Required, MaxLength(100)]
    public string Value { get; set; } = string.Empty; // e.g. "Coton"
}
