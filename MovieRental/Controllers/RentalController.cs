using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize]
public class RentalController(
    IRentalService rentalService,
    ICustomerAccountService customerAccounts,
    UserManager<ApplicationUser> userManager) : Controller
{
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Index() => View(await rentalService.GetAllAsync());

    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        // Le client vient de l'utilisateur connecté, jamais du formulaire.
        var userId = userManager.GetUserId(User)!;
        var customerId = await customerAccounts.EnsureCustomerAsync(userId);

        var result = await rentalService.RentAsync(movieId, customerId);
        if (result.Success) TempData["Success"] = "Film loué avec succès.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(MesLocations));
    }

    public async Task<IActionResult> MesLocations()
    {
        var customerId = await CurrentCustomerIdAsync();
        return View(customerId is null ? [] : await rentalService.GetRentalHistoryAsync(customerId.Value));
    }

    public async Task<IActionResult> Details(int id)
    {
        var customerId = await CurrentCustomerIdAsync();
        var rental = customerId is null ? null : await rentalService.GetRentalAsync(id, customerId.Value);
        // 404 et non 403 : ne pas révéler que cette location existe.
        return rental is null ? NotFound() : View(rental);
    }

    private async Task<int?> CurrentCustomerIdAsync() => (await userManager.GetUserAsync(User))?.CustomerId;
}
