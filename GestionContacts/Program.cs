using Microsoft.EntityFrameworkCore;
using GestionContacts.Data;
using GestionContacts.Models;
using GestionContacts.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add Entity Framework Core with SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add session support for cart
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add HttpContextAccessor and Services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<QrCodeService>();

var app = builder.Build();

// Ensure database is created and seed data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<AppDbContext>();
    
    // Check if we need to recreate the database (new tables/columns added)
    bool needsRecreate = false;
    try
    {
        // Try to access Features table - if it fails, we need to recreate
        _ = context.Features.Any();
        
        // Check if PhotoPath column exists by trying to access it
        var testContact = context.Contacts.Select(c => c.PhotoPath).FirstOrDefault();
    }
    catch
    {
        needsRecreate = true;
    }
    
    if (needsRecreate)
    {
        // Delete and recreate the database with new schema
        context.Database.EnsureDeleted();
    }
    
    context.Database.EnsureCreated();
    
    // Create uploads directory if it doesn't exist
    var uploadsPath = Path.Combine(app.Environment.WebRootPath, "uploads", "photos");
    if (!Directory.Exists(uploadsPath))
    {
        Directory.CreateDirectory(uploadsPath);
    }
    
    // Seed shop data if not exists
    await SeedShopDataAsync(context);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Seed shop features and offers
async Task SeedShopDataAsync(AppDbContext context)
{
    // Check if features already exist
    if (await context.Features.AnyAsync())
        return;

    // Create features
    var features = new List<Feature>
    {
        new Feature
        {
            Name = "TrueCaller Lookup",
            Description = "Get caller ID information and spam detection for your contacts",
            Icon = "fas fa-phone-alt",
            Price = 4.99m,
            FeatureKey = "truecaller",
            IsActive = true
        },
        new Feature
        {
            Name = "vCard QR Generator",
            Description = "Generate QR codes for easy contact sharing",
            Icon = "fas fa-qrcode",
            Price = 2.99m,
            FeatureKey = "vcard_qr",
            IsActive = true
        },
        new Feature
        {
            Name = "Bulk SMS",
            Description = "Send SMS messages to multiple contacts at once",
            Icon = "fas fa-comments",
            Price = 9.99m,
            FeatureKey = "bulk_sms",
            IsActive = true
        },
        new Feature
        {
            Name = "Contact Analytics",
            Description = "Get insights and statistics about your contact list",
            Icon = "fas fa-chart-bar",
            Price = 3.99m,
            FeatureKey = "analytics",
            IsActive = true
        },
        new Feature
        {
            Name = "Auto-Sync",
            Description = "Automatically sync contacts with Google and Outlook",
            Icon = "fas fa-sync",
            Price = 5.99m,
            FeatureKey = "auto_sync",
            IsActive = true
        },
        new Feature
        {
            Name = "Duplicate Detector",
            Description = "Find and merge duplicate contacts automatically",
            Icon = "fas fa-copy",
            Price = 2.99m,
            FeatureKey = "duplicates",
            IsActive = true
        },
        new Feature
        {
            Name = "Birthday Reminders",
            Description = "Get notified about upcoming birthdays",
            Icon = "fas fa-birthday-cake",
            Price = 1.99m,
            FeatureKey = "birthdays",
            IsActive = true
        },
        new Feature
        {
            Name = "PDF Export",
            Description = "Export your contacts as beautifully formatted PDF documents",
            Icon = "fas fa-file-pdf",
            Price = 2.99m,
            FeatureKey = "pdf_export",
            IsActive = true
        }
    };

    context.Features.AddRange(features);
    await context.SaveChangesAsync();

    // Create offers (bundles)
    var allFeatures = await context.Features.ToListAsync();
    
    // Pro Bundle - All features
    var proBundle = new Offer
    {
        Name = "Pro Bundle",
        Description = "Get all premium features at a massive discount",
        Icon = "fas fa-crown",
        Price = 19.99m,
        OriginalPrice = allFeatures.Sum(f => f.Price),
        IsActive = true
    };
    context.Offers.Add(proBundle);
    await context.SaveChangesAsync();

    // Add all features to pro bundle
    foreach (var feature in allFeatures)
    {
        context.OfferFeatures.Add(new OfferFeature
        {
            OfferId = proBundle.Id,
            FeatureId = feature.Id
        });
    }

    // Communication Pack - TrueCaller + Bulk SMS
    var truecaller = allFeatures.First(f => f.FeatureKey == "truecaller");
    var bulkSms = allFeatures.First(f => f.FeatureKey == "bulk_sms");
    
    var commPack = new Offer
    {
        Name = "Communication Pack",
        Description = "Enhanced calling features and bulk messaging",
        Icon = "fas fa-satellite-dish",
        Price = 9.99m,
        OriginalPrice = truecaller.Price + bulkSms.Price,
        IsActive = true
    };
    context.Offers.Add(commPack);
    await context.SaveChangesAsync();

    context.OfferFeatures.Add(new OfferFeature { OfferId = commPack.Id, FeatureId = truecaller.Id });
    context.OfferFeatures.Add(new OfferFeature { OfferId = commPack.Id, FeatureId = bulkSms.Id });

    // Organization Pack - Analytics + Duplicates + Sync
    var analytics = allFeatures.First(f => f.FeatureKey == "analytics");
    var duplicates = allFeatures.First(f => f.FeatureKey == "duplicates");
    var autoSync = allFeatures.First(f => f.FeatureKey == "auto_sync");
    
    var orgPack = new Offer
    {
        Name = "Organization Pack",
        Description = "Keep your contacts organized and synced",
        Icon = "fas fa-layer-group",
        Price = 7.99m,
        OriginalPrice = analytics.Price + duplicates.Price + autoSync.Price,
        IsActive = true
    };
    context.Offers.Add(orgPack);
    await context.SaveChangesAsync();

    context.OfferFeatures.Add(new OfferFeature { OfferId = orgPack.Id, FeatureId = analytics.Id });
    context.OfferFeatures.Add(new OfferFeature { OfferId = orgPack.Id, FeatureId = duplicates.Id });
    context.OfferFeatures.Add(new OfferFeature { OfferId = orgPack.Id, FeatureId = autoSync.Id });

    await context.SaveChangesAsync();
}
