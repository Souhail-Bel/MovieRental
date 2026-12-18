namespace MovieRental.ViewModels;

public class MovieAnalyticsViewModel
{
    public PagedMoviesResult AvailablePagedSample { get; set; } = null!;
    public List<GenreMovieCountVm> MovieCountsByGenre { get; set; } = new();
    public List<MostRentedMovieVm> MostRentedMovies { get; set; } = new();
    public List<MovieListItemVm> NeverRentedMovies { get; set; } = new();
    public double AverageRentalsPerCustomer { get; set; }
}