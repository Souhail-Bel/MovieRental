using MovieRental.Models;

namespace MovieRental.Services;

public interface IReviewService
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> GetAverageRatingAsync(int movieId);
}