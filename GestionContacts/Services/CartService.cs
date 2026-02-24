using Microsoft.EntityFrameworkCore;
using GestionContacts.Data;
using GestionContacts.Models;

namespace GestionContacts.Services;

public class CartService
{
    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CartService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    private string GetSessionId()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session == null) return string.Empty;

        var sessionId = session.GetString("CartSessionId");
        if (string.IsNullOrEmpty(sessionId))
        {
            sessionId = Guid.NewGuid().ToString();
            session.SetString("CartSessionId", sessionId);
        }
        return sessionId;
    }

    public async Task<List<CartItem>> GetCartItemsAsync()
    {
        var sessionId = GetSessionId();
        return await _context.CartItems
            .Include(ci => ci.Feature)
            .Include(ci => ci.Offer)
                .ThenInclude(o => o!.OfferFeatures)
                    .ThenInclude(of => of.Feature)
            .Where(ci => ci.SessionId == sessionId)
            .OrderBy(ci => ci.AddedAt)
            .ToListAsync();
    }

    public async Task<int> GetCartCountAsync()
    {
        var sessionId = GetSessionId();
        return await _context.CartItems.CountAsync(ci => ci.SessionId == sessionId);
    }

    public async Task<decimal> GetCartTotalAsync()
    {
        var items = await GetCartItemsAsync();
        return items.Sum(ci => ci.Feature?.Price ?? ci.Offer?.Price ?? 0);
    }

    public async Task<bool> AddFeatureAsync(int featureId)
    {
        var sessionId = GetSessionId();
        
        // Check if already in cart
        var exists = await _context.CartItems
            .AnyAsync(ci => ci.SessionId == sessionId && ci.FeatureId == featureId);
        
        if (exists) return false;

        var feature = await _context.Features.FindAsync(featureId);
        if (feature == null || !feature.IsActive) return false;

        _context.CartItems.Add(new CartItem
        {
            SessionId = sessionId,
            FeatureId = featureId,
            AddedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AddOfferAsync(int offerId)
    {
        var sessionId = GetSessionId();
        
        // Check if already in cart
        var exists = await _context.CartItems
            .AnyAsync(ci => ci.SessionId == sessionId && ci.OfferId == offerId);
        
        if (exists) return false;

        var offer = await _context.Offers.FindAsync(offerId);
        if (offer == null || !offer.IsActive) return false;

        _context.CartItems.Add(new CartItem
        {
            SessionId = sessionId,
            OfferId = offerId,
            AddedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveItemAsync(int cartItemId)
    {
        var sessionId = GetSessionId();
        var item = await _context.CartItems
            .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.SessionId == sessionId);

        if (item == null) return false;

        _context.CartItems.Remove(item);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task ClearCartAsync()
    {
        var sessionId = GetSessionId();
        var items = await _context.CartItems
            .Where(ci => ci.SessionId == sessionId)
            .ToListAsync();

        _context.CartItems.RemoveRange(items);
        await _context.SaveChangesAsync();
    }

    public async Task<Purchase?> CheckoutAsync()
    {
        var sessionId = GetSessionId();
        var items = await GetCartItemsAsync();

        if (!items.Any()) return null;

        var purchase = new Purchase
        {
            SessionId = sessionId,
            PurchaseDate = DateTime.UtcNow,
            Total = items.Sum(ci => ci.Feature?.Price ?? ci.Offer?.Price ?? 0),
            Items = items.Select(ci => new PurchaseItem
            {
                ItemName = ci.Feature?.Name ?? ci.Offer?.Name ?? "Unknown",
                FeatureKey = ci.Feature?.FeatureKey ?? (ci.Offer != null ? $"offer_{ci.Offer.Id}" : ""),
                Price = ci.Feature?.Price ?? ci.Offer?.Price ?? 0
            }).ToList()
        };

        _context.Purchases.Add(purchase);
        
        // Clear cart
        _context.CartItems.RemoveRange(items);
        
        await _context.SaveChangesAsync();
        return purchase;
    }

    public async Task<bool> IsFeatureInCartAsync(int featureId)
    {
        var sessionId = GetSessionId();
        return await _context.CartItems
            .AnyAsync(ci => ci.SessionId == sessionId && ci.FeatureId == featureId);
    }

    public async Task<bool> IsOfferInCartAsync(int offerId)
    {
        var sessionId = GetSessionId();
        return await _context.CartItems
            .AnyAsync(ci => ci.SessionId == sessionId && ci.OfferId == offerId);
    }
}

