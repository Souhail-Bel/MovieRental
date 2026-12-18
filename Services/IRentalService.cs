using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IRentalService
{
    Task<(bool Success, string Message)> RentMovieAsync(int movieId, int customerId);
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}