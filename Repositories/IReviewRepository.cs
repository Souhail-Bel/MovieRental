using MovieRental.Models;

namespace MovieRental.Repositories;

public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> GetAverageRatingAsync(int movieId);
}