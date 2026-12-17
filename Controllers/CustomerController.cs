using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Route("[controller]")]
public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var includeQuery = _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        var selectQuery = _db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipTypeName = c.MembershipType != null ? c.MembershipType.Name : string.Empty,
                DiscountPercent = c.MembershipType != null ? c.MembershipType.DiscountPercent : 0
            });

        Console.WriteLine("=== SQL INCLUDE ===\n" + includeQuery.ToQueryString());
        Console.WriteLine("=== SQL SELECT ===\n" + selectQuery.ToQueryString());

        var customers = await selectQuery.ToListAsync();
        return View(customers);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            LoadMemberships();
            return View(customer);
        }

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}