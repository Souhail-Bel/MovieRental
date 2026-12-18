using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movieRepo;
    private readonly IGenericRepository<Genre, CatalogDbContext> _genreRepo;

    public MovieService(
        IMovieRepository movieRepo,
        IGenericRepository<Genre, CatalogDbContext> genreRepo)
    {
        _movieRepo = movieRepo;
        _genreRepo = genreRepo;
    }

    public Task<List<MovieListItemVm>> GetByGenreNameAsync(string genreName) =>
        _movieRepo.Query()
            .AsNoTracking()
            .Where(m => m.Genre != null && m.Genre.Name == genreName)
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    public Task<List<MovieListItemVm>> GetAllSortedByNameThenGenreAsync() =>
        _movieRepo.Query()
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    public Task<List<MovieListItemVm>> GetByGenreIdAsync(Guid genreId) =>
        _movieRepo.Query()
            .AsNoTracking()
            .Where(m => m.GenreId == genreId)
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    public async Task<PagedMoviesResult> GetAvailableByGenrePagedAsync(Guid? genreId, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var deferredQuery = _movieRepo.Query()
            .AsNoTracking()
            .Where(m => m.IsAvailable);

        if (genreId.HasValue)
            deferredQuery = deferredQuery.Where(m => m.GenreId == genreId.Value);

        var pagedQuery = deferredQuery
            .OrderBy(m => m.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            });

        var deferredSql = pagedQuery.ToQueryString();

        // Intentional premature ToList() for comparison against deferred SQL
        var eagerBaseQuery = _movieRepo.Query().AsNoTracking().Include(m => m.Genre);
        var eagerSql = eagerBaseQuery.ToQueryString();
        var materializedTooEarly = await eagerBaseQuery.ToListAsync();
        _ = materializedTooEarly
            .Where(m => m.IsAvailable && (!genreId.HasValue || m.GenreId == genreId.Value))
            .OrderBy(m => m.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var totalCount = await deferredQuery.CountAsync();
        var items = await pagedQuery.ToListAsync();

        return new PagedMoviesResult(items, totalCount, page, pageSize, deferredSql, eagerSql);
    }

    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _movieRepo.Query()
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    public Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync() =>
        _genreRepo.Query()
            .AsNoTracking()
            .SelectMany(
                g => g.Movies.DefaultIfEmpty(),
                (g, m) => new { g.Id, g.Name, MovieId = m != null ? (int?)m.Id : null })
            .GroupBy(x => new { x.Id, x.Name })
            .Select(grp => new GenreMovieCountVm
            {
                GenreId = grp.Key.Id,
                GenreName = grp.Key.Name,
                MovieCount = grp.Count(x => x.MovieId != null)
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToListAsync();

    public Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = BuildSearchQuery(keyword, genreId, onlyAvailable);

        return query
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();
    }

    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        var hasAnyMovie = await _movieRepo.Query().AnyAsync(m => m.GenreId == genreId);
        var allOtherGenres = await _movieRepo.Query().AllAsync(m => m.GenreId != genreId);
        return !hasAnyMovie && allOtherGenres;
    }

    public async Task<(List<MovieListItemVm> Items, int TotalCount)> GetCatalogPageAsync(
        string? keyword, Guid? genreId, bool onlyAvailable, string? sortOrder, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        var query = BuildSearchQuery(keyword, genreId, onlyAvailable);

        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            "id" => query.OrderBy(m => m.Id),
            "id_desc" => query.OrderByDescending(m => m.Id),
            _ => query.OrderBy(m => m.Name)
        };

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<List<MovieListItemVm>> GetByReleaseAsync(int year, int? month)
    {
        var query = _movieRepo.Query()
            .AsNoTracking()
            .Where(m => m.Year == year);

        if (month.HasValue)
            query = query.Where(m => m.Month == month.Value);

        return query
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();
    }

    public Task<Movie?> GetByIdAsync(int id) =>
        _movieRepo.GetByIdAsync(id);

    public Task<Movie?> GetByIdWithGenreAsync(int id) =>
        _movieRepo.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await _movieRepo.AddAsync(movie);
        await _movieRepo.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Movie input)
    {
        var movie = await _movieRepo.GetByIdAsync(input.Id);
        if (movie is null)
            return false;

        movie.Name = input.Name;
        movie.Year = input.Year;
        movie.Month = input.Month;
        movie.GenreId = input.GenreId;

        _movieRepo.Update(movie);
        await _movieRepo.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var movie = await _movieRepo.GetByIdAsync(id);
        if (movie is null)
            return false;

        _movieRepo.Remove(movie);
        await _movieRepo.SaveChangesAsync();
        return true;
    }

    private IQueryable<Movie> BuildSearchQuery(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = _movieRepo.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalized = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(normalized));
        }

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return query;
    }
}