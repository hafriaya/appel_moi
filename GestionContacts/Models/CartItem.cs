using System.ComponentModel.DataAnnotations;

namespace GestionContacts.Models;

public class CartItem
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string SessionId { get; set; } = string.Empty;

    public int? FeatureId { get; set; }
    public Feature? Feature { get; set; }

    public int? OfferId { get; set; }
    public Offer? Offer { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

