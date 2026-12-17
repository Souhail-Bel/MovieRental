using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;

namespace MovieRental.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public List<SelectListItem> Customers { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public string? MongoWarning { get; set; }
}
