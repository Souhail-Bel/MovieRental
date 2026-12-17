using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Route("Movie")]
public class MovieController : Controller
{
    private static readonly List<Movie> Movies =
    [
        new() { Id = 1, Name = "Inception" },
        new() { Id = 2, Name = "The Matrix" },
        new() { Id = 3, Name = "Interstellar" },
        new() { Id = 4, Name = "Blade Runner 2049" }
    ];

    private static readonly List<Customer> Customers =
    [
        new() { Id = 1, Name = "Amal Ben Salah" },
        new() { Id = 2, Name = "Youssef Trabelsi" },
        new() { Id = 3, Name = "Sarra Gharbi" }
    ];

    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index()
    {
        return View(Movies);
    }

    [HttpGet("Edit/{id:int}")]
    public IActionResult Edit(int id)
    {
        return Content($"Test Id {id}");
    }

    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month)
    {
        var message = month.HasValue
            ? $"Films sortis en {month:D2}/{year}"
            : $"Films sortis en {year}";

        return Content(message);
    }

    [HttpGet("Details/{id:int}")]
    public IActionResult Details(int id)
    {
        var movie = Movies.FirstOrDefault(m => m.Id == id);
        if (movie is null)
            return NotFound();

        var viewModel = new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = Customers
        };

        return View(viewModel);
    }

    [HttpGet("CustomerDetails/{id:int}")]
    public IActionResult CustomerDetails(int id)
    {
        var customer = Customers.FirstOrDefault(c => c.Id == id);
        return Content(customer?.Name ?? "Client introuvable");
    }
}