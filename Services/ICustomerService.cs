using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface ICustomerService
{
    Task<List<CustomerListItemViewModel>> GetAllProjectedAsync();
    Task<List<SelectListItem>> GetMembershipSelectListAsync();
    Task<List<SelectListItem>> GetCustomerSelectListAsync();
    Task<int> GetDefaultMembershipTypeIdAsync();
    Task<Customer> CreateAsync(Customer customer);
    Task<bool> DeleteAsync(int id);
}
