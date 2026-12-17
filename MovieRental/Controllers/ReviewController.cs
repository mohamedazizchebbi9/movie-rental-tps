using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Controllers;

public class ReviewController : Controller
{
    private readonly IMongoCollection<Review> _reviews;
    private readonly CatalogDbContext _catalog;

    public ReviewController(IMongoCollection<Review> reviews, CatalogDbContext catalog)
    {
        _reviews = reviews;
        _catalog = catalog;
    }

    public async Task<IActionResult> Index(int movieId)
    {
        var movie = await _catalog.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie == null) return NotFound();

        var reviews = await _reviews.Find(r => r.MovieId == movieId)
                                    .SortByDescending(r => r.CreatedAt)
                                    .ToListAsync();
        ViewData["MovieName"] = movie.Name;
        return View(reviews);
    }

    public async Task<IActionResult> Create(int movieId)
    {
        if (!await _catalog.Movies.AnyAsync(m => m.Id == movieId)) return NotFound();
        return View(new Review { MovieId = movieId, Rating = 5 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("MovieId,Author,Rating,Comment")] Review review, string? tagsText)
    {
        // No foreign key in MongoDB, so the application has to check that the movie exists
        if (!await _catalog.Movies.AnyAsync(m => m.Id == review.MovieId)) return NotFound();
        if (!ModelState.IsValid) return View(review);

        review.Tags = (tagsText ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        review.CreatedAt = DateTime.UtcNow;

        await _reviews.InsertOneAsync(review);
        return RedirectToAction(nameof(Index), new { movieId = review.MovieId });
    }
}