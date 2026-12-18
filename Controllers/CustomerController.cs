using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using Microsoft.AspNetCore.Authorization;

namespace MovieRental.Controllers;

[Authorize(Roles = "Admin")]
[Route("[controller]")]
public class CustomerController : Controller
{
    private readonly ICustomerService _customerService;

    public CustomerController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var customers = await _customerService.GetAllProjectedAsync();
        return View(customers);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Memberships = await _customerService.GetMembershipSelectListAsync();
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
            ViewBag.Memberships = await _customerService.GetMembershipSelectListAsync();
            return View(customer);
        }

        await _customerService.CreateAsync(customer);
        return RedirectToAction(nameof(Index));
    }
}
