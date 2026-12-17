using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyMvcApp.Data;
using MyMvcApp.Models;

namespace MyMvcApp.Controllers;

public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rentals;

    public RentalController(ApplicationDbContext catalog, RentalDbContext rentals)
    {
        _catalog = catalog;
        _rentals = rentals;
    }

    public async Task<IActionResult> Index()
    {
        var rentals = await _rentals.Rentals
            .Include(rental => rental.Customer)
            .AsNoTracking()
            .OrderByDescending(rental => rental.RentedAt)
            .ToListAsync();

        return View(rentals);
    }

    public async Task<IActionResult> Rent(int movieId)
    {
        var movie = await _catalog.Movies
            .AsNoTracking()
            .FirstOrDefaultAsync(movie => movie.Id == movieId && movie.IsAvailable);

        return movie == null ? NotFound() : View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int movieId, string customerName)
    {
        if (string.IsNullOrWhiteSpace(customerName) || customerName.Length > 200)
        {
            ModelState.AddModelError(
                nameof(customerName),
                "Enter a customer name of no more than 200 characters.");
            var movie = await _catalog.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == movieId && item.IsAvailable);
            if (movie == null) return NotFound();
            return View(movie);
        }

        var claimedMovie = await _catalog.Movies
            .Where(movie => movie.Id == movieId && movie.IsAvailable)
            .ExecuteUpdateAsync(update => update.SetProperty(movie => movie.IsAvailable, false));

        if (claimedMovie == 0) return BadRequest("Movie not available");

        var rental = new Rental
        {
            MovieId = movieId,
            Customer = new Customer { Name = customerName.Trim() },
            RentedAt = DateTime.UtcNow
        };

        _rentals.Rentals.Add(rental);
        try
        {
            await _rentals.SaveChangesAsync();
        }
        catch (Exception saveException)
        {
            try
            {
                await _catalog.Movies
                    .Where(movie => movie.Id == movieId && !movie.IsAvailable)
                    .ExecuteUpdateAsync(update => update.SetProperty(movie => movie.IsAvailable, true));
            }
            catch (Exception restoreException)
            {
                throw new AggregateException(
                    "Saving the rental failed, and the movie's availability could not be restored.",
                    saveException,
                    restoreException);
            }

            throw;
        }

        TempData["RentalSuccess"] = "The movie was rented successfully.";
        return RedirectToAction(nameof(Index));
    }
}
