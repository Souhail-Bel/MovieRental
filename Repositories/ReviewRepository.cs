using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _collection;

    public ReviewRepository(IConfiguration config)
    {
        var settings = MongoClientSettings.FromConnectionString(config["Mongo:ConnectionString"]);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(2);
        var client = new MongoClient(settings);
        _collection = client.GetDatabase(config["Mongo:Database"]).GetCollection<Review>("reviews");
    }

    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _collection.Find(r => r.MovieId == movieId)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync();

    public Task AddAsync(Review review) =>
        _collection.InsertOneAsync(review);

    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var result = await _collection.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();

        return result?.Avg;
    }
}