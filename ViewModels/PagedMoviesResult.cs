namespace MovieRental.ViewModels;

public record PagedMoviesResult(
    List<MovieListItemVm> Items,
    int TotalCount,
    int Page,
    int PageSize,
    string DeferredSql,
    string EagerSql
);
