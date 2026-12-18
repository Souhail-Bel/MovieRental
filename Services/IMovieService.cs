using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IMovieService
{
    Task<List<MovieListItemVm>> GetByGenreNameAsync(string genreName);
    Task<List<MovieListItemVm>> GetAllSortedByNameThenGenreAsync();
    Task<List<MovieListItemVm>> GetByGenreIdAsync(Guid genreId);
    Task<PagedMoviesResult> GetAvailableByGenrePagedAsync(Guid? genreId, int page, int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync();
    Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
    Task<(List<MovieListItemVm> Items, int TotalCount)> GetCatalogPageAsync(
        string? keyword, Guid? genreId, bool onlyAvailable, string? sortOrder, int page, int pageSize);
    Task<List<MovieListItemVm>> GetByReleaseAsync(int year, int? month);
    Task<Movie?> GetByIdAsync(int id);
    Task<Movie?> GetByIdWithGenreAsync(int id);
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(Movie input);
    Task<bool> DeleteAsync(int id);
}