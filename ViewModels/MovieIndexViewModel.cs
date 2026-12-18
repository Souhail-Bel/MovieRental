using Microsoft.AspNetCore.Mvc.Rendering;

namespace MovieRental.ViewModels;

public class MovieIndexViewModel
{
    public List<MovieListItemVm> Movies { get; set; } = new();
    public string? Keyword { get; set; }
    public Guid? GenreId { get; set; }
    public bool OnlyAvailable { get; set; }
    public List<SelectListItem> Genres { get; set; } = new();
    public string CurrentSort { get; set; } = string.Empty;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 5;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
