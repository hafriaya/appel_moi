using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestionContacts.Models;
using GestionContacts.Data;

namespace GestionContacts.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly AppDbContext _context;

    public HomeController(ILogger<HomeController> logger, AppDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Get statistics for the dashboard
        ViewBag.TotalContacts = await _context.Contacts.CountAsync();
        ViewBag.FavoritesCount = await _context.Contacts.CountAsync(c => c.IsFavorite);
        ViewBag.CategoriesCount = await _context.Contacts.Select(c => c.Category).Distinct().CountAsync();
        
        // Get category breakdown
        ViewBag.FamilyCount = await _context.Contacts.CountAsync(c => c.Category == "Family");
        ViewBag.WorkCount = await _context.Contacts.CountAsync(c => c.Category == "Work");
        ViewBag.FriendsCount = await _context.Contacts.CountAsync(c => c.Category == "Friends");
        
        // Get recent contacts (last 3 added)
        ViewBag.RecentContacts = await _context.Contacts
            .OrderByDescending(c => c.Id)
            .Take(3)
            .ToListAsync();
        
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

