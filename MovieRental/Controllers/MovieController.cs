using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

public class MovieController(
    IMovieService movieService,
    IGenreService genreService,
    IRentalService rentalService,
    ICustomerService customerService,
    IReviewService reviewService) : Controller
{
    public async Task<IActionResult> Index(
        string? keyword, Guid? genreId, bool onlyAvailable, string? sortOrder, int page = 1, int pageSize = 10) =>
        View(new MovieIndexViewModel
        {
            Movies = await movieService.GetCatalogPageAsync(keyword, genreId, onlyAvailable, sortOrder, page, pageSize),
            Genres = await genreService.GetAllAsync(),
            Keyword = keyword,
            GenreId = genreId,
            OnlyAvailable = onlyAvailable,
            SortOrder = sortOrder
        });

    public async Task<IActionResult> Details(int id)
    {
        var vm = await BuildDetailsAsync(id, new Review());
        return vm is null ? NotFound() : View(vm);
    }

    private async Task<MovieDetailsViewModel?> BuildDetailsAsync(int id, Review newReview)
    {
        var movie = await movieService.GetAsync(id);
        if (movie is null) return null;
        return new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await reviewService.GetByMovieAsync(id),
            AverageRating = await reviewService.GetAverageRatingAsync(id),
            NewReview = newReview,
            Customers = new SelectList(await customerService.GetListAsync(), "Id", "Name")
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await rentalService.RentAsync(id, customerId);
        if (result.Success) TempData["Success"] = "Film loué avec succès.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(
        int id,
        [Bind("Author,Rating,Comment,IsSpoiler,Language", Prefix = "NewReview")] Review review,
        string? tagsText)
    {
        // MongoDB ne connaît pas SQL Server : l'application vérifie elle-même que le film existe.
        if (!await movieService.ExistsAsync(id)) return NotFound();
        if (!ModelState.IsValid) return View("Details", await BuildDetailsAsync(id, review));
        await reviewService.AddAsync(id, review, tagsText);
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (ModelState.IsValid)
        {
            var result = await movieService.CreateAsync(movie.Name, movie.GenreId);
            if (result.Success) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", result.Error!);
        }
        await LoadGenresAsync();
        return View(movie);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await movieService.GetAsync(id);
        if (movie is null) return NotFound();
        await LoadGenresAsync();
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await movieService.UpdateAsync(id, movie.Name, movie.GenreId);
            if (result.Success) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", result.Error!);
        }
        await LoadGenresAsync();
        return View(movie);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await movieService.GetAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await movieService.DeleteAsync(id);
        if (!result.Success) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenresAsync() =>
        ViewData["GenreId"] = new SelectList(await genreService.GetAllAsync(), nameof(Genre.Id), nameof(Genre.Name));
}
