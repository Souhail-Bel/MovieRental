using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Route("Movie")]
public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviews;

    public MovieController(
        ApplicationDbContext db,
        RentalDbContext rentalDb,
        RentalService rentalService,
        ReviewService reviews)
    {
        _db = db;
        _rentalDb = rentalDb;
        _rentalService = rentalService;
        _reviews = reviews;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre);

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

        var movies = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var viewModel = new MovieIndexViewModel
        {
            Movies = movies,
            CurrentSort = sortOrder ?? string.Empty,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return View(viewModel);
    }

    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie is null)
            return NotFound();

        var customers = await _rentalDb.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToListAsync();

        var viewModel = new MovieDetailsViewModel
        {
            Movie = movie,
            Customers = customers
        };

        try
        {
            viewModel.Reviews = await _reviews.GetByMovieAsync(id);
            viewModel.AverageRating = await _reviews.GetAverageRatingAsync(id);
        }
        catch (Exception)
        {
            viewModel.MongoWarning = "MongoDB indisponible. Démarrez le conteneur Docker pour consulter ou ajouter des avis.";
        }

        return View(viewModel);
    }

    [HttpPost("Rent/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var (success, message) = await _rentalService.RentMovieAsync(id, customerId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("AddReview/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(
        int id, int rating, string comment, string? tags, bool isSpoiler, string? language)
    {
        try
        {
            await _reviews.AddAsync(new Review
            {
                MovieId = id,
                Rating = Math.Clamp(rating, 1, 5),
                Comment = comment ?? string.Empty,
                Tags = (tags ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                IsSpoiler = isSpoiler ? true : null,
                Language = string.IsNullOrWhiteSpace(language) ? null : language.Trim()
            });
        }
        catch (Exception)
        {
            TempData["Error"] = "Impossible d'enregistrer l'avis : MongoDB n'est pas joignable.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        PopulateGenres();
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Year,Month,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            PopulateGenres(movie.GenreId);
            return View(movie);
        }

        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null)
            return NotFound();

        PopulateGenres(movie.GenreId);
        return View(movie);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Year,Month,GenreId")] Movie input)
    {
        if (id != input.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            PopulateGenres(input.GenreId);
            return View(input);
        }

        var movie = await _db.Movies.FindAsync(id);
        if (movie is null)
            return NotFound();

        movie.Name = input.Name;
        movie.Year = input.Year;
        movie.Month = input.Month;
        movie.GenreId = input.GenreId;

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie is null)
            return NotFound();

        return View(movie);
    }

    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public async Task<IActionResult> ByRelease(int year, int? month)
    {
        var query = _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.Year == year);

        if (month.HasValue)
            query = query.Where(m => m.Month == month.Value);

        var movies = await query.OrderBy(m => m.Name).ToListAsync();

        var viewModel = new MovieIndexViewModel
        {
            Movies = movies,
            Page = 1,
            PageSize = Math.Max(1, movies.Count),
            TotalCount = movies.Count
        };

        return View("Index", viewModel);
    }

    private void PopulateGenres(Guid? selectedGenreId = null)
    {
        ViewBag.GenreId = new SelectList(
            _db.Genres.AsNoTracking().OrderBy(g => g.Name),
            "Id",
            "Name",
            selectedGenreId);
    }
}
