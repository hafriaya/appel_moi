using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestionContacts.Data;
using GestionContacts.Models;
using GestionContacts.Services;

namespace GestionContacts.Controllers;

public class ContactController : Controller
{
    private readonly AppDbContext _context;
    private readonly QrCodeService _qrCodeService;
    private readonly IWebHostEnvironment _environment;
    private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
    private const long MaxFileSize = 2 * 1024 * 1024; // 2MB

    public ContactController(AppDbContext context, QrCodeService qrCodeService, IWebHostEnvironment environment)
    {
        _context = context;
        _qrCodeService = qrCodeService;
        _environment = environment;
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
        ViewBag.FavoritesCount = await _context.Contacts.CountAsync(c => c.IsFavorite);
        ViewBag.SearchString = searchString;
        ViewBag.CategoryFilter = categoryFilter;

        // Order by favorites first, then by name
        return View(await contacts.OrderByDescending(c => c.IsFavorite).ThenBy(c => c.FullName).ToListAsync());
    }

    // POST: Contact/ToggleFavorite/5
    [HttpPost]
    public async Task<IActionResult> ToggleFavorite(int id)
    {
        var contact = await _context.Contacts.FindAsync(id);
        if (contact == null)
        {
            return Json(new { success = false });
        }

        contact.IsFavorite = !contact.IsFavorite;
        await _context.SaveChangesAsync();

        return Json(new { success = true, isFavorite = contact.IsFavorite });
    }

    // GET: Contact/ExportToCsv
    public async Task<IActionResult> ExportToCsv()
    {
        var contacts = await _context.Contacts.OrderBy(c => c.FullName).ToListAsync();
        
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Id,FullName,Email,Phone,Address,Category,IsFavorite");
        
        foreach (var contact in contacts)
        {
            // Escape fields that might contain commas or quotes
            var address = contact.Address?.Replace("\"", "\"\"") ?? "";
            var fullName = contact.FullName.Replace("\"", "\"\"");
            
            csv.AppendLine($"{contact.Id},\"{fullName}\",\"{contact.Email}\",\"{contact.Phone}\",\"{address}\",\"{contact.Category}\",{contact.IsFavorite}");
        }
        
        var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
        var fileName = $"contacts_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        
        return File(bytes, "text/csv", fileName);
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
    public async Task<IActionResult> Create([Bind("Id,FullName,Email,Phone,Address,Category,IsFavorite")] Contact contact, IFormFile? photo)
    {
        if (ModelState.IsValid)
        {
            // Handle photo upload
            if (photo != null)
            {
                var photoPath = await SavePhotoAsync(photo);
                if (photoPath != null)
                {
                    contact.PhotoPath = photoPath;
                }
            }
            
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
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Email,Phone,Address,Category,IsFavorite,PhotoPath")] Contact contact, IFormFile? photo, bool removePhoto = false)
    {
        if (id != contact.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                // Get existing contact to preserve photo if not changed
                var existingContact = await _context.Contacts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
                
                // Handle photo removal
                if (removePhoto && existingContact?.PhotoPath != null)
                {
                    DeletePhoto(existingContact.PhotoPath);
                    contact.PhotoPath = null;
                }
                // Handle new photo upload
                else if (photo != null)
                {
                    // Delete old photo if exists
                    if (existingContact?.PhotoPath != null)
                    {
                        DeletePhoto(existingContact.PhotoPath);
                    }
                    
                    var photoPath = await SavePhotoAsync(photo);
                    if (photoPath != null)
                    {
                        contact.PhotoPath = photoPath;
                    }
                }
                // Keep existing photo
                else if (!removePhoto && existingContact?.PhotoPath != null)
                {
                    contact.PhotoPath = existingContact.PhotoPath;
                }
                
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
            
            // Delete photo if exists
            if (!string.IsNullOrEmpty(contact.PhotoPath))
            {
                DeletePhoto(contact.PhotoPath);
            }
            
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

    private async Task<string?> SavePhotoAsync(IFormFile photo)
    {
        // Validate file size
        if (photo.Length > MaxFileSize)
        {
            ModelState.AddModelError("photo", "File size cannot exceed 2MB");
            return null;
        }

        // Validate file extension
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (!_allowedExtensions.Contains(extension))
        {
            ModelState.AddModelError("photo", "Only JPG, PNG, and GIF files are allowed");
            return null;
        }

        // Generate unique filename
        var fileName = $"{Guid.NewGuid()}{extension}";
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "photos");
        var filePath = Path.Combine(uploadsFolder, fileName);

        // Ensure directory exists
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        // Save file
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await photo.CopyToAsync(stream);
        }

        return $"/uploads/photos/{fileName}";
    }

    private void DeletePhoto(string photoPath)
    {
        if (string.IsNullOrEmpty(photoPath)) return;

        var filePath = Path.Combine(_environment.WebRootPath, photoPath.TrimStart('/'));
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }

    // GET: Contact/GenerateQR/5
    public async Task<IActionResult> GenerateQR(int? id)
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

        var qrCode = _qrCodeService.GenerateVCardQrCode(contact);
        return File(qrCode, "image/png", $"qr_{contact.FullName.Replace(" ", "_")}.png");
    }

    // GET: Contact/QRCodeImage/5 - Returns QR as image for display
    public async Task<IActionResult> QRCodeImage(int? id)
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

        var qrCode = _qrCodeService.GenerateVCardQrCode(contact, 8);
        return File(qrCode, "image/png");
    }

    // GET: Contact/Import
    public IActionResult Import()
    {
        return View();
    }

    // POST: Contact/Import
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile csvFile)
    {
        if (csvFile == null || csvFile.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select a CSV file to import.";
            return View();
        }

        if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "Please upload a valid CSV file.";
            return View();
        }

        var importedCount = 0;
        var skippedCount = 0;
        var errors = new List<string>();

        try
        {
            using var reader = new StreamReader(csvFile.OpenReadStream());
            var headerLine = await reader.ReadLineAsync();
            
            if (string.IsNullOrEmpty(headerLine))
            {
                TempData["ErrorMessage"] = "CSV file is empty.";
                return View();
            }

            // Parse header to find column indices
            var headers = ParseCsvLine(headerLine);
            var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < headers.Length; i++)
            {
                columnMap[headers[i].Trim()] = i;
            }

            // Required columns
            if (!columnMap.ContainsKey("FullName") && !columnMap.ContainsKey("Full Name") && !columnMap.ContainsKey("Name"))
            {
                TempData["ErrorMessage"] = "CSV must contain a 'FullName' or 'Name' column.";
                return View();
            }

            var lineNumber = 1;
            while (!reader.EndOfStream)
            {
                lineNumber++;
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                try
                {
                    var values = ParseCsvLine(line);
                    
                    var fullName = GetColumnValue(values, columnMap, "FullName", "Full Name", "Name");
                    var email = GetColumnValue(values, columnMap, "Email", "E-mail", "EmailAddress");
                    var phone = GetColumnValue(values, columnMap, "Phone", "Telephone", "PhoneNumber", "Mobile");
                    var address = GetColumnValue(values, columnMap, "Address", "Location");
                    var category = GetColumnValue(values, columnMap, "Category", "Group", "Type");

                    if (string.IsNullOrWhiteSpace(fullName))
                    {
                        errors.Add($"Line {lineNumber}: Missing name, skipped.");
                        skippedCount++;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(email))
                    {
                        errors.Add($"Line {lineNumber}: Missing email, skipped.");
                        skippedCount++;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(phone))
                    {
                        errors.Add($"Line {lineNumber}: Missing phone, skipped.");
                        skippedCount++;
                        continue;
                    }

                    // Check for duplicate by email
                    var existingContact = await _context.Contacts
                        .FirstOrDefaultAsync(c => c.Email.ToLower() == email.ToLower());
                    
                    if (existingContact != null)
                    {
                        errors.Add($"Line {lineNumber}: Email '{email}' already exists, skipped.");
                        skippedCount++;
                        continue;
                    }

                    // Create new contact
                    var contact = new Contact
                    {
                        FullName = fullName.Trim(),
                        Email = email.Trim(),
                        Phone = phone.Trim(),
                        Address = address?.Trim(),
                        Category = string.IsNullOrWhiteSpace(category) ? "Other" : category.Trim(),
                        IsFavorite = false
                    };

                    _context.Contacts.Add(contact);
                    importedCount++;
                }
                catch (Exception ex)
                {
                    errors.Add($"Line {lineNumber}: Error - {ex.Message}");
                    skippedCount++;
                }
            }

            await _context.SaveChangesAsync();

            if (importedCount > 0)
            {
                TempData["SuccessMessage"] = $"Successfully imported {importedCount} contact(s). {skippedCount} skipped.";
            }
            else
            {
                TempData["ErrorMessage"] = $"No contacts imported. {skippedCount} skipped.";
            }

            ViewBag.Errors = errors;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error processing file: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    private string[] ParseCsvLine(string line)
    {
        var result = new List<string>();
        var inQuotes = false;
        var currentValue = new System.Text.StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    // Escaped quote
                    currentValue.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(currentValue.ToString());
                currentValue.Clear();
            }
            else
            {
                currentValue.Append(c);
            }
        }

        result.Add(currentValue.ToString());
        return result.ToArray();
    }

    private string GetColumnValue(string[] values, Dictionary<string, int> columnMap, params string[] possibleNames)
    {
        foreach (var name in possibleNames)
        {
            if (columnMap.TryGetValue(name, out int index) && index < values.Length)
            {
                var value = values[index].Trim().Trim('"');
                if (!string.IsNullOrEmpty(value))
                    return value;
            }
        }
        return string.Empty;
    }
}

