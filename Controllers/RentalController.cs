using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize]
[Route("Rental")]
public class RentalController : Controller
{
    private readonly IRentalService _rentalService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentalService, UserManager<ApplicationUser> userManager)
    {
        _rentalService = rentalService;
        _userManager = userManager;
    }

    [HttpPost("Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var (success, message) = await _rentalService.RentMovieForUserAsync(movieId, userId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(MesLocations));
    }

    [HttpGet("MesLocations")]
    public async Task<IActionResult> MesLocations()
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var rentals = await _rentalService.GetRentalHistoryForUserAsync(userId);
        return View(rentals);
    }

    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var (details, isForbidden) = await _rentalService.GetRentalDetailsForUserAsync(
            id, userId, User.IsInRole("Admin"));

        if (isForbidden)
            return Forbid();

        if (details is null)
            return NotFound();

        return View(details);
    }

    [HttpPost("Rendre/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rendre(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var (success, message, isForbidden) = await _rentalService.ReturnMovieForUserAsync(
            id, userId, User.IsInRole("Admin"));

        if (isForbidden)
            return Forbid();

        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(MesLocations));
    }
}
