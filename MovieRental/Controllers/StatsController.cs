using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize(Roles = Roles.Admin)]
public class StatsController(IGenreService genreService, IRentalService rentalService) : Controller
{
    public async Task<IActionResult> Index() => View(new StatsViewModel
    {
        MoviesByGenre = await genreService.GetMovieCountByGenreAsync(),
        MostRented = await rentalService.GetMostRentedMoviesAsync(5),
        NeverRented = await rentalService.GetNeverRentedMoviesAsync(),
        AverageRentalsPerCustomer = await rentalService.GetAverageRentalsPerCustomerAsync()
    });
}
