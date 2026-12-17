using Microsoft.EntityFrameworkCore;
using MovieRental.Models;

namespace MovieRental.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Genre>().HasData(
            new Genre { Id = 1, Name = "Action" },
            new Genre { Id = 2, Name = "Drame" },
            new Genre { Id = 3, Name = "Comédie" }
        );

        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", Year = 2010, Month = 7, GenreId = 1, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator", Year = 2000, Month = 5, GenreId = 1, IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", Year = 2014, Month = 11, GenreId = 2, IsAvailable = true },
            new Movie { Id = 4, Name = "The Dark Knight", Year = 2008, Month = 7, GenreId = 1, IsAvailable = true },
            new Movie { Id = 5, Name = "Parasite", Year = 2019, Month = 5, GenreId = 2, IsAvailable = true },
            new Movie { Id = 6, Name = "The Intouchables", Year = 2011, Month = 11, GenreId = 3, IsAvailable = true }
        );
    }
}