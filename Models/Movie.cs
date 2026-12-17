using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom du film doit contenir entre 2 et 100 caractères.")]
    public string Name { get; set; } = string.Empty;

    [Range(1900, 2100, ErrorMessage = "L'année doit être comprise entre 1900 et 2100.")]
    public int? Year { get; set; }

    [Range(1, 12, ErrorMessage = "Le mois doit être compris entre 1 et 12.")]
    public int? Month { get; set; }

    [ConcurrencyCheck]
    public bool IsAvailable { get; set; } = true;

    [Required(ErrorMessage = "Le genre est obligatoire.")]
    public Guid? GenreId { get; set; }

    public Genre? Genre { get; set; }
}
