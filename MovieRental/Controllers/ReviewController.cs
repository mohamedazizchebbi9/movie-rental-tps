using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

public class ReviewController(IReviewService reviewService, IMovieService movieService) : Controller
{
    public async Task<IActionResult> Index(int movieId)
    {
        var movie = await movieService.GetAsync(movieId);
        if (movie is null) return NotFound();
        ViewData["MovieName"] = movie.Name;
        return View(await reviewService.GetByMovieAsync(movieId));
    }

    public async Task<IActionResult> Create(int movieId) =>
        await movieService.ExistsAsync(movieId)
            ? View(new Review { MovieId = movieId, Rating = 5 })
            : NotFound();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("MovieId,Author,Rating,Comment")] Review review, string? tagsText)
    {
        // Pas de clé étrangère dans MongoDB : l'application vérifie que le film existe.
        if (!await movieService.ExistsAsync(review.MovieId)) return NotFound();
        if (!ModelState.IsValid) return View(review);
        await reviewService.AddAsync(review.MovieId, review, tagsText);
        return RedirectToAction(nameof(Index), new { movieId = review.MovieId });
    }
}
