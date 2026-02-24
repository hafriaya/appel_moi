using Microsoft.EntityFrameworkCore;
using GestionContacts.Models;

namespace GestionContacts.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Contact> Contacts { get; set; } = null!;
    
    // Shop entities
    public DbSet<Feature> Features { get; set; } = null!;
    public DbSet<Offer> Offers { get; set; } = null!;
    public DbSet<OfferFeature> OfferFeatures { get; set; } = null!;
    public DbSet<CartItem> CartItems { get; set; } = null!;
    public DbSet<Purchase> Purchases { get; set; } = null!;
    public DbSet<PurchaseItem> PurchaseItems { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure OfferFeature many-to-many relationship
        modelBuilder.Entity<OfferFeature>()
            .HasKey(of => new { of.OfferId, of.FeatureId });

        modelBuilder.Entity<OfferFeature>()
            .HasOne(of => of.Offer)
            .WithMany(o => o.OfferFeatures)
            .HasForeignKey(of => of.OfferId);

        modelBuilder.Entity<OfferFeature>()
            .HasOne(of => of.Feature)
            .WithMany(f => f.OfferFeatures)
            .HasForeignKey(of => of.FeatureId);

        // Configure CartItem relationships
        modelBuilder.Entity<CartItem>()
            .HasOne(ci => ci.Feature)
            .WithMany(f => f.CartItems)
            .HasForeignKey(ci => ci.FeatureId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CartItem>()
            .HasOne(ci => ci.Offer)
            .WithMany(o => o.CartItems)
            .HasForeignKey(ci => ci.OfferId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure Purchase -> PurchaseItem relationship
        modelBuilder.Entity<PurchaseItem>()
            .HasOne(pi => pi.Purchase)
            .WithMany(p => p.Items)
            .HasForeignKey(pi => pi.PurchaseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
