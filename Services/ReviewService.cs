using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepo;

    public ReviewService(IReviewRepository reviewRepo)
    {
        _reviewRepo = reviewRepo;
    }

    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviewRepo.GetByMovieAsync(movieId);

    public Task AddAsync(Review review) =>
        _reviewRepo.AddAsync(review);

    public Task<double?> GetAverageRatingAsync(int movieId) =>
        _reviewRepo.GetAverageRatingAsync(movieId);
}