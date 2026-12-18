using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize(Roles = "Admin")]
[Route("UserManagement")]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync();

        var model = new List<UserListItemVm>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            model.Add(new UserListItemVm
            {
                Email = user.Email ?? user.UserName ?? string.Empty,
                City = user.City,
                Roles = string.Join(", ", roles),
                CustomerId = user.CustomerId
            });
        }

        return View(model);
    }
}