namespace MovieRental.ViewModels;

public class UserListItemVm
{
    public string Email { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Roles { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
}