namespace MovieRental.ViewModels;

public class RentalHistoryItemVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public DateTime RentedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}
