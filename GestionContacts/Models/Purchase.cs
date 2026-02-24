using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionContacts.Models;

public class Purchase
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string SessionId { get; set; } = string.Empty;

    public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Total { get; set; }

    public List<PurchaseItem> Items { get; set; } = new();
}

