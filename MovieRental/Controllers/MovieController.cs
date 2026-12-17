using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

public class MovieController : Controller
{
    private readonly CatalogDbContext _db;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviewService;

    public MovieController(CatalogDbContext db, RentalService rentalService, ReviewService reviewService)
    {
        _db = db;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    private async Task LoadGenresAsync()
    {
        ViewData["GenreId"] = new SelectList(
            await _db.Genres.AsNoTracking().OrderBy(genre => genre.Name).ToListAsync(),
            nameof(Genre.Id),
            nameof(Genre.Name));
    }

    public async Task<IActionResult> Index(string? sortOrder, int? page, int? pageSize)
    {
        const int defaultPageSize = 10;
        const int maximumPageSize = 100;

        var currentPageSize = pageSize is > 0 and <= maximumPageSize
            ? pageSize.Value
            : defaultPageSize;
        var currentPage = Math.Max(page ?? 1, 1);
        IQueryable<Movie> movies = _db.Movies
            .AsNoTracking()
            .Include(movie => movie.Genre);

        ViewData["CurrentSort"] = sortOrder;
        ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
        ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";
        ViewData["PageSize"] = currentPageSize;

        movies = sortOrder switch
        {
            "name" => movies.OrderBy(movie => movie.Name).ThenBy(movie => movie.Id),
            "name_desc" => movies.OrderByDescending(movie => movie.Name).ThenBy(movie => movie.Id),
            "genre" => movies.OrderBy(movie => movie.Genre!.Name).ThenBy(movie => movie.Id),
            "genre_desc" => movies.OrderByDescending(movie => movie.Genre!.Name).ThenBy(movie => movie.Id),
            _ => movies.OrderBy(movie => movie.Id)
        };

        var totalMovies = await movies.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalMovies / (double)currentPageSize));
        currentPage = Math.Min(currentPage, totalPages);

        ViewData["Page"] = currentPage;
        ViewData["TotalPages"] = totalPages;

        var results = await movies
            .Skip((currentPage - 1) * currentPageSize)
            .Take(currentPageSize)
            .ToListAsync();

        return View(results);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var vm = await BuildDetailsAsync(id.Value, new Review());
        return vm == null ? NotFound() : View(vm);
    }

    // Builds the Details page from three sources. Used by Details (GET)
    // and by AddReview when validation fails (page shown again with errors).
    private async Task<MovieDetailsViewModel?> BuildDetailsAsync(int id, Review newReview)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);                 // SQL Server: CinemaDb_TP4
        if (movie == null) return null;

        var customers = await _rentalService.GetCustomersAsync();  // SQL Server: RentalDb_TP4

        return new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await _reviewService.GetByMovieAsync(id),             // MongoDB
            AverageRating = await _reviewService.GetAverageRatingAsync(id), // MongoDB
            NewReview = newReview,
            Customers = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name))
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentalService.RentAsync(id, customerId);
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
        // MongoDB knows nothing about SQL Server: the application checks the "foreign key".
        if (!await _db.Movies.AnyAsync(m => m.Id == id)) return NotFound();

        if (!ModelState.IsValid)
        {
            var vm = await BuildDetailsAsync(id, review);
            return View("Details", vm);
        }

        review.MovieId = id;   // from the URL, not from the form
        review.Tags = (tagsText ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        await _reviewService.AddAsync(review);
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
        if (!await _db.Genres.AnyAsync(genre => genre.Id == movie.GenreId))
        {
            ModelState.AddModelError(nameof(movie.GenreId), "Sélectionnez un genre valide.");
        }

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync();
            return View(movie);
        }

        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _db.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        await LoadGenresAsync();
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
    {
        if (id != movie.Id) return NotFound();

        if (!await _db.Genres.AnyAsync(genre => genre.Id == movie.GenreId))
        {
            ModelState.AddModelError(nameof(movie.GenreId), "Sélectionnez un genre valide.");
        }

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync();
            return View(movie);
        }

        var existingMovie = await _db.Movies.FindAsync(id);
        if (existingMovie == null) return NotFound();

        existingMovie.Name = movie.Name;
        existingMovie.GenreId = movie.GenreId;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie == null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        _db.Movies.Remove(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
