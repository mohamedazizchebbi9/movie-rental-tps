using MovieRental.Models;

namespace MovieRental.ViewModels;

// Everything the Details page needs, from two data sources.
public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;              // SQL Server: CinemaDb_TP4
    public List<Review> Reviews { get; set; } = new();     // MongoDB
    public double? AverageRating { get; set; }             // MongoDB (aggregation)
    public Review NewReview { get; set; } = new();         // "Donner un avis" form
}
