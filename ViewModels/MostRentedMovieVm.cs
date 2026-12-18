namespace MovieRental.ViewModels;

public class MostRentedMovieVm
{
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public int RentalCount { get; set; }
}