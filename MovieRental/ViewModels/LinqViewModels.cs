using MovieRental.Models;

namespace MovieRental.ViewModels;

public record MovieListItemVm(int Id, string Name, string GenreName, bool IsAvailable);

public record GenreCountVm(string GenreName, int MovieCount);

public record MostRentedMovieVm(int MovieId, string Title, int RentalCount);

public record RentalHistoryItemVm(int RentalId, int MovieId, string MovieTitle, DateTime RentedAt);

public record RentalListItemVm(int RentalId, string MovieTitle, string CustomerName, DateTime RentedAt);

public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public class MovieIndexViewModel
{
    public PagedResult<MovieListItemVm> Movies { get; init; } = null!;
    public List<Genre> Genres { get; init; } = new();
    public string? Keyword { get; init; }
    public Guid? GenreId { get; init; }
    public bool OnlyAvailable { get; init; }
    public string? SortOrder { get; init; }
}

public class StatsViewModel
{
    public List<GenreCountVm> MoviesByGenre { get; init; } = new();
    public List<MostRentedMovieVm> MostRented { get; init; } = new();
    public List<MovieListItemVm> NeverRented { get; init; } = new();
    public double AverageRentalsPerCustomer { get; init; }
}

public record UserListItemVm(string Email, string City);
