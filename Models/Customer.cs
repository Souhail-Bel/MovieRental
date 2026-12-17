using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du client est obligatoire.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
}
