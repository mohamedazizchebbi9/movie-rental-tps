using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public interface IReviewService
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task<double?> GetAverageRatingAsync(int movieId);
    Task AddAsync(int movieId, Review review, string? tagsText);
}

public class ReviewService(IReviewRepository reviews) : IReviewService
{
    public Task<List<Review>> GetByMovieAsync(int movieId) => reviews.GetByMovieAsync(movieId);

    public Task<double?> GetAverageRatingAsync(int movieId) => reviews.GetAverageRatingAsync(movieId);

    public Task AddAsync(int movieId, Review review, string? tagsText)
    {
        review.MovieId = movieId;   // vient de l'URL, pas du formulaire
        review.CreatedAt = DateTime.UtcNow;
        review.Tags = (tagsText ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        return reviews.AddAsync(review);
    }
}
