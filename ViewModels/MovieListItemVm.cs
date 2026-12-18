namespace MovieRental.ViewModels;

public class MovieListItemVm
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? Year { get; set; }
    public int? Month { get; set; }
    public string GenreName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}