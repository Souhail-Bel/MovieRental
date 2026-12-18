namespace MovieRental.ViewModels;

public class RentalDetailsVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public string GenreName { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime RentedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}
