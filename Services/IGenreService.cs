using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;

namespace MovieRental.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllWithMoviesAsync();
    Task<List<SelectListItem>> GetSelectListAsync(Guid? selectedGenreId = null);
    Task CreateAsync(Genre genre);
    Task<bool> DeleteAsync(Guid id);
}