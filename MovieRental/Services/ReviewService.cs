using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Services;

// All MongoDB access for customer reviews.
public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IMongoCollection<Review> reviews) => _reviews = reviews;

    // All reviews of one movie: db.reviews.find({ MovieId: id }).sort({ CreatedAt: -1 })
    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();

    // Insert one review: db.reviews.insertOne({...}). No SaveChanges, no change tracking.
    public async Task AddAsync(Review review)
    {
        review.CreatedAt = DateTime.UtcNow;
        await _reviews.InsertOneAsync(review);
    }

    // Average rating, computed BY MONGODB with an aggregation pipeline:
    //   $match { MovieId: id }  ->  $group { _id: "$MovieId", Average: { $avg: "$Rating" } }
    // Returns null when the movie has no reviews (no group is produced).
    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();

        return result?.Average;
    }
}
