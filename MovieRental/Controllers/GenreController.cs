using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

// Liste publique ; création, édition et suppression réservées à l'administrateur.
[Authorize(Roles = Roles.Admin)]
public class GenreController(IGenreService genreService) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await genreService.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        await genreService.CreateAsync(genre.Name);
        TempData["Success"] = $"Genre « {genre.Name} » créé.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await genreService.GetAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id) return NotFound();
        if (!ModelState.IsValid) return View(genre);
        SetMessage(await genreService.UpdateAsync(id, genre.Name), "Genre modifié.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        SetMessage(await genreService.DeleteAsync(id), "Genre supprimé.");
        return RedirectToAction(nameof(Index));
    }

    private void SetMessage(OperationResult result, string success)
    {
        if (result.Success) TempData["Success"] = success;
        else TempData["Error"] = result.Error;
    }
}
