using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Repositories;

// Volontairement indépendant de IGenericRepository<T> (voir Q3) : MongoDB n'a ni DbContext,
// ni suivi des modifications, ni SaveChanges.
public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> GetAverageRatingAsync(int movieId);
}

public class ReviewRepository(IMongoCollection<Review> reviews) : IReviewRepository
{
    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        reviews.Find(r => r.MovieId == movieId)
               .SortByDescending(r => r.CreatedAt)
               .ToListAsync();

    // Écriture immédiate : pas d'unité de travail côté MongoDB.
    public Task AddAsync(Review review) => reviews.InsertOneAsync(review);

    // Moyenne calculée par MongoDB ($match puis $group) ; null si le film n'a aucun avis.
    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var result = await reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();
        return result?.Average;
    }
}
