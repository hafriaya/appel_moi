using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestionContacts.Data;
using GestionContacts.Services;

namespace GestionContacts.Controllers;

public class ShopController : Controller
{
    private readonly AppDbContext _context;
    private readonly CartService _cartService;

    public ShopController(AppDbContext context, CartService cartService)
    {
        _context = context;
        _cartService = cartService;
    }

    public async Task<IActionResult> Index()
    {
        var features = await _context.Features
            .Where(f => f.IsActive)
            .ToListAsync();
        
        // Order client-side (SQLite doesn't support decimal in ORDER BY)
        features = features.OrderBy(f => f.Name).ToList();

        var offers = await _context.Offers
            .Include(o => o.OfferFeatures)
                .ThenInclude(of => of.Feature)
            .Where(o => o.IsActive)
            .ToListAsync();
        
        // Order client-side (SQLite doesn't support decimal in ORDER BY)
        offers = offers.OrderBy(o => o.Price).ToList();

        // Get cart info for UI state
        var cartCount = await _cartService.GetCartCountAsync();
        var featuresInCart = new HashSet<int>();
        var offersInCart = new HashSet<int>();

        foreach (var feature in features)
        {
            if (await _cartService.IsFeatureInCartAsync(feature.Id))
                featuresInCart.Add(feature.Id);
        }

        foreach (var offer in offers)
        {
            if (await _cartService.IsOfferInCartAsync(offer.Id))
                offersInCart.Add(offer.Id);
        }

        ViewBag.Features = features;
        ViewBag.Offers = offers;
        ViewBag.CartCount = cartCount;
        ViewBag.FeaturesInCart = featuresInCart;
        ViewBag.OffersInCart = offersInCart;

        return View();
    }
}

