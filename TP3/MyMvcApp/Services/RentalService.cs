using Microsoft.EntityFrameworkCore;
using MyMvcApp.Data;
using MyMvcApp.Models;

namespace MyMvcApp.Services;

// Result returned to the controller: Success, or the error message to display.
public record RentalResult(bool Success, string? Error);

// Renting a movie touches TWO databases:
//   - CinemaDb_TP3 (ApplicationDbContext): Movie.IsAvailable
//   - RentalDb_TP3 (RentalDbContext): a new Rental row
// There is no transaction covering both, so the service protects the operation with
// a conditional UPDATE (optimistic concurrency) and a compensating action.
public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rentals;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rentals)
    {
        _catalog = catalog;
        _rentals = rentals;
    }

    public Task<List<Customer>> GetCustomersAsync() =>
        _rentals.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rentals.Customers.AnyAsync(c => c.Id == customerId))
            return new(false, "Client introuvable.");

        // 1. CATALOGUE: claim the movie only if it is still available.
        //    UPDATE Movies SET IsAvailable = 0 WHERE Id = @id AND IsAvailable = 1
        //    Check and change happen in ONE statement: two simultaneous rentals
        //    cannot both succeed.
        var claimed = await _catalog.Movies
            .Where(m => m.Id == movieId && m.IsAvailable)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false));

        if (claimed == 0)
            return new(false, "Ce film n'existe pas ou est déjà loué.");

        // 2. LOCATION: record the rental in the other database.
        _rentals.Rentals.Add(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        });

        try
        {
            await _rentals.SaveChangesAsync();
            return new(true, null);
        }
        catch (DbUpdateException)
        {
            // 3. COMPENSATION: step 2 failed, so undo step 1 by hand.
            await _catalog.Movies
                .Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
            return new(false, "La location a échoué ; le film a été remis disponible.");
        }
    }
}
