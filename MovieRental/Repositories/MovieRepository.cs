using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<List<Movie>> GetByGenreAsync(Guid genreId);
    Task<List<Movie>> GetAvailableAsync();
    Task<Movie?> GetWithGenreAsync(int id);
}

public class MovieRepository(CatalogDbContext context) : CatalogRepository<Movie>(context), IMovieRepository
{
    public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        Query().Include(m => m.Genre).Where(m => m.GenreId == genreId).ToListAsync();

    public Task<List<Movie>> GetAvailableAsync() =>
        Query().Include(m => m.Genre).Where(m => m.IsAvailable).ToListAsync();

    public Task<Movie?> GetWithGenreAsync(int id) =>
        Query().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
}
