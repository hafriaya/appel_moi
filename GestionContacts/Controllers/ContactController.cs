using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestionContacts.Data;
using GestionContacts.Models;

namespace GestionContacts.Controllers;

public class ContactController : Controller
{
    private readonly AppDbContext _context;

    public ContactController(AppDbContext context)
    {
        _context = context;
    }

    // GET: Contact
    public async Task<IActionResult> Index(string searchString, string categoryFilter)
    {
        var contacts = from c in _context.Contacts select c;

        if (!string.IsNullOrEmpty(searchString))
        {
            contacts = contacts.Where(c => c.FullName.Contains(searchString) 
                || c.Email.Contains(searchString) 
                || c.Phone.Contains(searchString));
        }

        if (!string.IsNullOrEmpty(categoryFilter))
        {
            contacts = contacts.Where(c => c.Category == categoryFilter);
        }

        ViewBag.Categories = await _context.Contacts.Select(c => c.Category).Distinct().ToListAsync();
        ViewBag.TotalContacts = await _context.Contacts.CountAsync();
        ViewBag.SearchString = searchString;
        ViewBag.CategoryFilter = categoryFilter;

        return View(await contacts.OrderBy(c => c.FullName).ToListAsync());
    }

    // GET: Contact/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var contact = await _context.Contacts
            .FirstOrDefaultAsync(m => m.Id == id);
        if (contact == null)
        {
            return NotFound();
        }

        return View(contact);
    }

    // GET: Contact/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Contact/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,FullName,Email,Phone,Address,Category")] Contact contact)
    {
        if (ModelState.IsValid)
        {
            _context.Add(contact);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Contact '{contact.FullName}' created successfully!";
            return RedirectToAction(nameof(Index));
        }
        return View(contact);
    }

    // GET: Contact/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var contact = await _context.Contacts.FindAsync(id);
        if (contact == null)
        {
            return NotFound();
        }
        return View(contact);
    }

    // POST: Contact/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Email,Phone,Address,Category")] Contact contact)
    {
        if (id != contact.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(contact);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Contact '{contact.FullName}' updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ContactExists(contact.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(contact);
    }

    // GET: Contact/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var contact = await _context.Contacts
            .FirstOrDefaultAsync(m => m.Id == id);
        if (contact == null)
        {
            return NotFound();
        }

        return View(contact);
    }

    // POST: Contact/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var contact = await _context.Contacts.FindAsync(id);
        if (contact != null)
        {
            var contactName = contact.FullName;
            _context.Contacts.Remove(contact);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Contact '{contactName}' deleted successfully!";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ContactExists(int id)
    {
        return _context.Contacts.Any(e => e.Id == id);
    }
}

