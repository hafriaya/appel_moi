using System.ComponentModel.DataAnnotations;

namespace GestionContacts.Models;

public class Contact
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Full Name is required")]
    [Display(Name = "Full Name")]
    [StringLength(100, ErrorMessage = "Full Name cannot exceed 100 characters")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    [Display(Name = "Email")]
    [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone is required")]
    [Display(Name = "Phone")]
    [StringLength(20, ErrorMessage = "Phone cannot exceed 20 characters")]
    public string Phone { get; set; } = string.Empty;

    [Display(Name = "Address")]
    [StringLength(200, ErrorMessage = "Address cannot exceed 200 characters")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Category is required")]
    [Display(Name = "Category")]
    [StringLength(50, ErrorMessage = "Category cannot exceed 50 characters")]
    public string Category { get; set; } = string.Empty;

    [Display(Name = "Favorite")]
    public bool IsFavorite { get; set; } = false;

    [Display(Name = "Photo")]
    [StringLength(255)]
    public string? PhotoPath { get; set; }
}

