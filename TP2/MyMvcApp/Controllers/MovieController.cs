using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyMvcApp.Data;
using MyMvcApp.Models;

namespace MyMvcApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    public MovieController(ApplicationDbContext db) => _db = db;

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
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie == null ? NotFound() : View(movie);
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
