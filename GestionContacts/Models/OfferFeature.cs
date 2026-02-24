namespace GestionContacts.Models;

public class OfferFeature
{
    public int OfferId { get; set; }
    public Offer Offer { get; set; } = null!;

    public int FeatureId { get; set; }
    public Feature Feature { get; set; } = null!;
}

