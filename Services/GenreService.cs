using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre, CatalogDbContext> _genreRepo;

    public GenreService(IGenericRepository<Genre, CatalogDbContext> genreRepo)
    {
        _genreRepo = genreRepo;
    }

    public Task<List<Genre>> GetAllWithMoviesAsync() =>
        _genreRepo.Query()
            .AsNoTracking()
            .Include(g => g.Movies)
            .OrderBy(g => g.Name)
            .ToListAsync();

    public async Task<List<SelectListItem>> GetSelectListAsync(Guid? selectedGenreId = null)
    {
        var genres = await _genreRepo.Query()
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new { g.Id, g.Name })
            .ToListAsync();

        return genres.Select(g => new SelectListItem
        {
            Value = g.Id.ToString(),
            Text = g.Name,
            Selected = selectedGenreId.HasValue && g.Id == selectedGenreId.Value
        }).ToList();
    }

    public async Task CreateAsync(Genre genre)
    {
        if (genre.Id == Guid.Empty)
            genre.Id = Guid.NewGuid();

        await _genreRepo.AddAsync(genre);
        await _genreRepo.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var genre = await _genreRepo.GetByIdAsync(id);
        if (genre is null)
            return false;

        _genreRepo.Remove(genre);
        await _genreRepo.SaveChangesAsync();
        return true;
    }
}