using MovieRental.Models;

namespace MovieRental.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public List<Review> Reviews { get; set; } = new();
    public string? MongoWarning { get; set; }
}