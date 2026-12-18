using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IRentalService
{
    Task<(bool Success, string Message)> RentMovieAsync(int movieId, int customerId);
    Task<(bool Success, string Message)> RentMovieForUserAsync(int movieId, string userId);
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
    Task<List<RentalHistoryItemVm>> GetRentalHistoryForUserAsync(string userId);
    Task<(RentalDetailsVm? Details, bool IsForbidden)> GetRentalDetailsForUserAsync(
        int rentalId, string userId, bool isAdmin);
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
    Task<(bool Success, string Message, bool IsForbidden)> ReturnMovieForUserAsync(
        int rentalId, string userId, bool isAdmin);
}
