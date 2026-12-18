using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Route("[controller]")]
public class GenreController : Controller
{
    private readonly IGenreService _genreService;
    private readonly IMovieService _movieService;

    public GenreController(IGenreService genreService, IMovieService movieService)
    {
        _genreService = genreService;
        _movieService = movieService;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var genres = await _genreService.GetAllWithMoviesAsync();
        return View(genres);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
            return View(genre);

        await _genreService.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _movieService.CanDeleteGenreAsync(id))
        {
            TempData["Error"] = "Impossible de supprimer ce genre : il contient des films.";
            return RedirectToAction(nameof(Index));
        }

        await _genreService.DeleteAsync(id);
        TempData["Success"] = "Genre supprimé.";
        return RedirectToAction(nameof(Index));
    }
}
