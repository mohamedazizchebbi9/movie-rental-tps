using Microsoft.AspNetCore.Mvc.Rendering;
using MyMvcApp.Models;

namespace MyMvcApp.ViewModels;

// Everything the Details page needs, from three data sources.
public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;              // SQL Server: CinemaDb_TP3
    public List<Review> Reviews { get; set; } = new();     // MongoDB
    public double? AverageRating { get; set; }             // MongoDB (aggregation)
    public Review NewReview { get; set; } = new();         // "Donner un avis" form
    public SelectList? Customers { get; set; }             // SQL Server: RentalDb_TP3 ("Louer" form)
}
