using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MovieRental.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    // Logical link to Customer in rental.db (cross-DB)
    public int? CustomerId { get; set; }
}
