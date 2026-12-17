using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Controllers;

[Route("[controller]")]
public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    public GenreController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var genres = await _db.Genres
            .AsNoTracking()
            .Include(g => g.Movies)
            .OrderBy(g => g.Name)
            .ToListAsync();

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

        _db.Genres.Add(genre);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}