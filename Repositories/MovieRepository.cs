using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class MovieRepository : GenericRepository<Movie, CatalogDbContext>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context)
    {
    }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        DbSet.AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .OrderBy(m => m.Name)
            .ToListAsync();

    public Task<List<Movie>> GetAvailableAsync() =>
        DbSet.AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable)
            .OrderBy(m => m.Name)
            .ToListAsync();
}