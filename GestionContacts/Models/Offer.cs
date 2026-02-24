using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionContacts.Models;

public class Offer
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [StringLength(50)]
    public string Icon { get; set; } = "fas fa-gift";

    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal OriginalPrice { get; set; }

    public bool IsActive { get; set; } = true;

    public List<OfferFeature> OfferFeatures { get; set; } = new();
    public List<CartItem> CartItems { get; set; } = new();
}

