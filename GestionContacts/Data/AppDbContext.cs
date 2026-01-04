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
}

