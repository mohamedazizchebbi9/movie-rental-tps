using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IRentalService
{
    Task<OperationResult> RentAsync(int movieId, int customerId);
    Task<List<RentalListItemVm>> GetAllAsync();
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
    Task<RentalHistoryItemVm?> GetRentalAsync(int rentalId, int customerId);
    Task<List<Rental>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}

// Service qui traverse deux bases : le catalogue (Movie) et les locations (Rental, Customer).
public class RentalService(
    IMovieRepository movies,
    IGenericRepository<Rental> rentals,
    IGenericRepository<Customer> customers,
    ICatalogUnitOfWork catalogUnitOfWork,
    IRentalUnitOfWork rentalUnitOfWork,
    ILogger<RentalService> logger) : IRentalService
{
    private const string DeletedMovie = "(film supprimé du catalogue)";

    public async Task<OperationResult> RentAsync(int movieId, int customerId)
    {
        if (!await customers.Query().AnyAsync(c => c.Id == customerId))
            return OperationResult.Fail("Client introuvable.");

        var movie = await movies.GetByIdAsync(movieId);
        if (movie is null) return OperationResult.Fail("Ce film n'existe pas.");
        if (!movie.IsAvailable) return OperationResult.Fail("Ce film est déjà loué.");

        // 1. Catalogue : réserver le film. L'UPDATE porte sur la RowVersion lue plus haut :
        //    si un autre client a loué le film entre-temps, aucune ligne n'est modifiée.
        movie.IsAvailable = false;
        try
        {
            await catalogUnitOfWork.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Fail("Ce film vient d'être loué par un autre client.");
        }

        // 2. Locations : enregistrer la location dans l'autre base.
        var rental = new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow };
        await rentals.AddAsync(rental);
        try
        {
            await rentalUnitOfWork.SaveChangesAsync();
            return OperationResult.Ok;
        }
        catch (DbUpdateException ex)
        {
            // 3. Compensation : aucune transaction ne couvre les deux bases.
            logger.LogError(ex, "Location du film {MovieId} impossible, film remis disponible", movieId);
            rentals.Remove(rental);
            movie.IsAvailable = true;
            await catalogUnitOfWork.SaveChangesAsync();
            return OperationResult.Fail("La location a échoué ; le film a été remis disponible.");
        }
    }

    public async Task<List<RentalListItemVm>> GetAllAsync()
    {
        var rows = await rentals.Query()
            .OrderByDescending(r => r.RentedAt)
            .Select(r => new { r.Id, r.MovieId, CustomerName = r.Customer!.Name, r.RentedAt })
            .ToListAsync();
        var titles = await GetTitlesAsync(rows.Select(r => r.MovieId));
        return rows
            .Select(r => new RentalListItemVm(
                r.Id, titles.GetValueOrDefault(r.MovieId, DeletedMovie), r.CustomerName, r.RentedAt))
            .ToList();
    }

    // I.6 : deux requêtes au total, quel que soit le nombre de locations (pas de N+1).
    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rows = await rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Select(r => new { r.Id, r.MovieId, r.RentedAt })
            .ToListAsync();
        var titles = await GetTitlesAsync(rows.Select(r => r.MovieId));
        return rows
            .Select(r => new RentalHistoryItemVm(
                r.Id, r.MovieId, titles.GetValueOrDefault(r.MovieId, DeletedMovie), r.RentedAt))
            .ToList();
    }

    // Contrôle de propriété (voir Q11) : la location n'est renvoyée que si elle appartient au client.
    public async Task<RentalHistoryItemVm?> GetRentalAsync(int rentalId, int customerId)
    {
        var rental = await rentals.Query()
            .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);
        if (rental is null) return null;
        var titles = await GetTitlesAsync([rental.MovieId]);
        return new RentalHistoryItemVm(
            rental.Id, rental.MovieId, titles.GetValueOrDefault(rental.MovieId, DeletedMovie), rental.RentedAt);
    }

    // Titres de plusieurs films en une seule requête (WHERE Id IN ...).
    private async Task<Dictionary<int, string>> GetTitlesAsync(IEnumerable<int> movieIds)
    {
        var ids = movieIds.Distinct().ToList();
        if (ids.Count == 0) return new();
        return await movies.Query()
            .Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.Name })
            .ToDictionaryAsync(m => m.Id, m => m.Name);
    }

    // N°9 : les n dernières locations d'un client.
    public Task<List<Rental>> GetLastRentalsAsync(int customerId, int n) =>
        rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

    // N°10 : films les plus loués. Agrégation dans la base location, titres dans le catalogue.
    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();
        var titles = await GetTitlesAsync(counts.Select(x => x.MovieId));
        return counts
            .Select(x => new MostRentedMovieVm(
                x.MovieId, titles.GetValueOrDefault(x.MovieId, DeletedMovie), x.Count))
            .ToList();
    }

    // N°11 : films jamais loués. Les identifiants loués sont lus dans une base, exclus dans l'autre.
    public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();
        return await movies.Query()
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();
    }

    // N°12 : moyenne du nombre de locations par client, clients sans location compris.
    public async Task<double> GetAverageRentalsPerCustomerAsync() =>
        await customers.Query().AverageAsync(c => (double?)c.Rentals.Count()) ?? 0;
}
