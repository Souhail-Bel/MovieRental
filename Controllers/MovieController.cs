using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace MovieRental.Controllers;

[Route("Movie")]
public class MovieController : Controller
{
    private readonly IMovieService _movieService;
    private readonly IGenreService _genreService;
    private readonly ICustomerService _customerService;
    private readonly IRentalService _rentalService;
    private readonly IReviewService _reviewService;

    public MovieController(
        IMovieService movieService,
        IGenreService genreService,
        ICustomerService customerService,
        IRentalService rentalService,
        IReviewService reviewService)
    {
        _movieService = movieService;
        _genreService = genreService;
        _customerService = customerService;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    [AllowAnonymous]
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(
        string? keyword, Guid? genreId, bool onlyAvailable = false, string? sortOrder = null, int page = 1, int pageSize = 5)
    {
        var (items, totalCount) = await _movieService.GetCatalogPageAsync(
            keyword, genreId, onlyAvailable, sortOrder, page, pageSize);

        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)Math.Clamp(pageSize, 1, 50)));
        var viewModel = new MovieIndexViewModel
        {
            Movies = items,
            Keyword = keyword,
            GenreId = genreId,
            OnlyAvailable = onlyAvailable,
            Genres = await _genreService.GetSelectListAsync(genreId),
            CurrentSort = sortOrder ?? string.Empty,
            Page = Math.Clamp(page, 1, totalPages),
            PageSize = Math.Clamp(pageSize, 1, 50),
            TotalCount = totalCount
        };

        return View(viewModel);
    }

    [AllowAnonymous]
    [HttpGet("Analytics")]
    public async Task<IActionResult> Analytics(Guid? genreId, int page = 1, int pageSize = 5)
    {
        var pagedSample = await _movieService.GetAvailableByGenrePagedAsync(genreId, page, pageSize);
        Console.WriteLine("=== SQL QUERY #4 (DEFERRED) ===\n" + pagedSample.DeferredSql);
        Console.WriteLine("=== SQL QUERY #4 (EARLY TOLIST) ===\n" + pagedSample.EagerSql);

        var viewModel = new MovieAnalyticsViewModel
        {
            AvailablePagedSample = pagedSample,
            MovieCountsByGenre = await _movieService.GetMovieCountByGenreAsync(),
            MostRentedMovies = await _rentalService.GetMostRentedMoviesAsync(5),
            NeverRentedMovies = await _rentalService.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentalService.GetAverageRentalsPerCustomerAsync()
        };

        return View(viewModel);
    }

    [AllowAnonymous]
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _movieService.GetByIdWithGenreAsync(id);
        if (movie is null)
            return NotFound();

        var viewModel = new MovieDetailsViewModel
        {
            Movie = movie,
            Customers = await _customerService.GetCustomerSelectListAsync()
        };

        try
        {
            viewModel.Reviews = await _reviewService.GetByMovieAsync(id);
            viewModel.AverageRating = await _reviewService.GetAverageRatingAsync(id);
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
            await _reviewService.AddAsync(new Review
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

    [Authorize(Roles = "Admin")]
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        ViewBag.GenreId = await _genreService.GetSelectListAsync();
        return View();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Year,Month,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.GenreId = await _genreService.GetSelectListAsync(movie.GenreId);
            return View(movie);
        }

        await _movieService.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null)
            return NotFound();

        ViewBag.GenreId = await _genreService.GetSelectListAsync(movie.GenreId);
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Year,Month,GenreId")] Movie input)
    {
        if (id != input.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            ViewBag.GenreId = await _genreService.GetSelectListAsync(input.GenreId);
            return View(input);
        }

        if (!await _movieService.UpdateAsync(input))
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movieService.GetByIdWithGenreAsync(id);
        if (movie is null)
            return NotFound();

        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movieService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public async Task<IActionResult> ByRelease(int year, int? month)
    {
        var movies = await _movieService.GetByReleaseAsync(year, month);

        var viewModel = new MovieIndexViewModel
        {
            Movies = movies,
            Genres = await _genreService.GetSelectListAsync(),
            Page = 1,
            PageSize = Math.Max(1, movies.Count),
            TotalCount = movies.Count
        };

        return View("Index", viewModel);
    }
}
