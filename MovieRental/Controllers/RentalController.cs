using Microsoft.AspNetCore.Mvc;
using MovieRental.Services;

namespace MovieRental.Controllers;

public class RentalController(IRentalService rentalService) : Controller
{
    public async Task<IActionResult> Index() => View(await rentalService.GetAllAsync());
}
