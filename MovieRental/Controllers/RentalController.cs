using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;

namespace MovieRental.Controllers;

// Lists the rentals. Renting itself is done from Movie/Details through RentalService.
public class RentalController : Controller
{
    private readonly RentalDbContext _rentals;

    public RentalController(RentalDbContext rentals) => _rentals = rentals;

    public async Task<IActionResult> Index()
    {
        var rentals = await _rentals.Rentals
            .Include(rental => rental.Customer)
            .AsNoTracking()
            .OrderByDescending(rental => rental.RentedAt)
            .ToListAsync();

        return View(rentals);
    }
}
