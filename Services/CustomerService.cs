using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer, RentalDbContext> _customerRepo;
    private readonly IGenericRepository<MembershipType, RentalDbContext> _membershipRepo;

    public CustomerService(
        IGenericRepository<Customer, RentalDbContext> customerRepo,
        IGenericRepository<MembershipType, RentalDbContext> membershipRepo)
    {
        _customerRepo = customerRepo;
        _membershipRepo = membershipRepo;
    }

    public Task<List<CustomerListItemViewModel>> GetAllProjectedAsync() =>
        _customerRepo.Query()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipTypeName = c.MembershipType != null ? c.MembershipType.Name : string.Empty,
                DiscountPercent = c.MembershipType != null ? c.MembershipType.DiscountPercent : 0
            })
            .ToListAsync();

    public Task<List<SelectListItem>> GetMembershipSelectListAsync() =>
        _membershipRepo.Query()
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToListAsync();

    public Task<List<SelectListItem>> GetCustomerSelectListAsync() =>
        _customerRepo.Query()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToListAsync();

    public async Task<int> GetDefaultMembershipTypeIdAsync()
    {
        var id = await _membershipRepo.Query()
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => m.Id)
            .FirstOrDefaultAsync();

        return id == 0 ? 1 : id;
    }

    public async Task<Customer> CreateAsync(Customer customer)
    {
        await _customerRepo.AddAsync(customer);
        await _customerRepo.SaveChangesAsync();
        return customer;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var customer = await _customerRepo.GetByIdAsync(id);
        if (customer is null)
            return false;

        _customerRepo.Remove(customer);
        await _customerRepo.SaveChangesAsync();
        return true;
    }
}
