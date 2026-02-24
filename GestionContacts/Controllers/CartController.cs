using Microsoft.AspNetCore.Mvc;
using GestionContacts.Services;

namespace GestionContacts.Controllers;

public class CartController : Controller
{
    private readonly CartService _cartService;

    public CartController(CartService cartService)
    {
        _cartService = cartService;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _cartService.GetCartItemsAsync();
        var total = await _cartService.GetCartTotalAsync();

        ViewBag.CartItems = items;
        ViewBag.Total = total;

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> AddFeature(int featureId)
    {
        var success = await _cartService.AddFeatureAsync(featureId);
        var count = await _cartService.GetCartCountAsync();
        
        return Json(new { success, cartCount = count });
    }

    [HttpPost]
    public async Task<IActionResult> AddOffer(int offerId)
    {
        var success = await _cartService.AddOfferAsync(offerId);
        var count = await _cartService.GetCartCountAsync();
        
        return Json(new { success, cartCount = count });
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var success = await _cartService.RemoveItemAsync(cartItemId);
        var count = await _cartService.GetCartCountAsync();
        var total = await _cartService.GetCartTotalAsync();
        
        return Json(new { success, cartCount = count, total });
    }

    [HttpPost]
    public async Task<IActionResult> Clear()
    {
        await _cartService.ClearCartAsync();
        return Json(new { success = true, cartCount = 0 });
    }

    [HttpPost]
    public async Task<IActionResult> Checkout()
    {
        var purchase = await _cartService.CheckoutAsync();
        
        if (purchase == null)
        {
            TempData["ErrorMessage"] = "Your cart is empty.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Purchase completed successfully!";
        return RedirectToAction(nameof(Success), new { id = purchase.Id });
    }

    public IActionResult Success(int id)
    {
        // For now just show success message - in real app you'd verify the purchase belongs to user
        ViewBag.PurchaseId = id;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetCount()
    {
        var count = await _cartService.GetCartCountAsync();
        return Json(new { count });
    }
}

