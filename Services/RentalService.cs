using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movieRepo;
    private readonly IGenericRepository<Rental, RentalDbContext> _rentalRepo;
    private readonly IGenericRepository<Customer, RentalDbContext> _customerRepo;

    public RentalService(
        IMovieRepository movieRepo,
        IGenericRepository<Rental, RentalDbContext> rentalRepo,
        IGenericRepository<Customer, RentalDbContext> customerRepo)
    {
        _movieRepo = movieRepo;
        _rentalRepo = rentalRepo;
        _customerRepo = customerRepo;
    }

    public async Task<(bool Success, string Message)> RentMovieAsync(int movieId, int customerId)
    {
        var movie = await _movieRepo.GetByIdAsync(movieId);
        if (movie is null)
            return (false, "Film introuvable.");

        if (!movie.IsAvailable)
            return (false, "Ce film n'est pas disponible à la location.");

        var customerExists = await _customerRepo.Query().AnyAsync(c => c.Id == customerId);
        if (!customerExists)
            return (false, "Client introuvable.");

        movie.IsAvailable = false;
        _movieRepo.Update(movie);

        try
        {
            await _movieRepo.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Conflit de concurrence : ce film vient d'être loué par un autre utilisateur.");
        }

        try
        {
            await _rentalRepo.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rentalRepo.SaveChangesAsync();
            return (true, "Film loué avec succès !");
        }
        catch (Exception ex)
        {
            movie.IsAvailable = true;
            _movieRepo.Update(movie);
            await _movieRepo.SaveChangesAsync();
            return (false, $"Échec de la location ({ex.Message}). L'opération a été annulée.");
        }
    }

    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentalRepo.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        return await MapRentalsWithTitlesAsync(rentals);
    }

    public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
    {
        var rentals = await _rentalRepo.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

        return await MapRentalsWithTitlesAsync(rentals);
    }

    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentalRepo.Query()
            .AsNoTracking()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, RentalCount = g.Count() })
            .OrderByDescending(x => x.RentalCount)
            .Take(top)
            .ToListAsync();

        var movieIds = counts.Select(c => c.MovieId).ToList();
        var titles = await _movieRepo.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return counts.Select(c => new MostRentedMovieVm
        {
            MovieId = c.MovieId,
            MovieTitle = titles.GetValueOrDefault(c.MovieId, $"Film #{c.MovieId}"),
            RentalCount = c.RentalCount
        }).ToList();
    }

    public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedMovieIds = await _rentalRepo.Query()
            .AsNoTracking()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        var allCatalogIds = await _movieRepo.Query()
            .AsNoTracking()
            .Select(m => m.Id)
            .ToListAsync();

        var neverRentedIds = allCatalogIds.Except(rentedMovieIds).ToList();

        return await _movieRepo.Query()
            .AsNoTracking()
            .Where(m => neverRentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                Year = m.Year,
                Month = m.Month,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var hasCustomers = await _customerRepo.Query().AnyAsync();
        if (!hasCustomers)
            return 0;

        return await _customerRepo.Query()
            .AsNoTracking()
            .Select(c => (double)c.Rentals.Count())
            .AverageAsync();
    }

    // Two-query lookup across contexts avoids N+1 queries
    private async Task<List<RentalHistoryItemVm>> MapRentalsWithTitlesAsync(List<Rental> rentals)
    {
        if (rentals.Count == 0)
            return new List<RentalHistoryItemVm>();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movieRepo.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rentals.Select(r => new RentalHistoryItemVm
        {
            RentalId = r.Id,
            MovieId = r.MovieId,
            MovieTitle = titles.GetValueOrDefault(r.MovieId, $"Film #{r.MovieId}"),
            RentedAt = r.RentedAt
        }).ToList();
    }
}