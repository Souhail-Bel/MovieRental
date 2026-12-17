using Microsoft.EntityFrameworkCore;
using MovieRental.Models;

namespace MovieRental.Data;

public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<(bool Success, string Message)> RentMovieAsync(int movieId, int customerId)
    {
        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null)
            return (false, "Film introuvable.");

        if (!movie.IsAvailable)
            return (false, "Ce film n'est pas disponible à la location.");

        var customerExists = await _rental.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists)
            return (false, "Client introuvable.");

        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Conflit de concurrence : ce film vient d'être loué par un autre utilisateur.");
        }

        try
        {
            _rental.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.SaveChangesAsync();
            return (true, "Film loué avec succès !");
        }
        catch (Exception ex)
        {
            // Compensating action since catalog and rental live in separate databases
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
            return (false, $"Échec de la location ({ex.Message}). L'opération a été annulée.");
        }
    }
}
