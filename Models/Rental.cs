namespace MovieRental.Models;

public class Rental
{
    public int Id { get; set; }
    // Logical reference to Movie in catalog.db (cannot use a SQL FK cross-DB)
    public int MovieId { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime RentedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReturnedAt { get; set; }
}
