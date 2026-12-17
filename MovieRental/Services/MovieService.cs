using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IMovieService
{
    Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName);
    Task<List<Movie>> GetAllSortedAsync();
    Task<List<Movie>> GetMoviesByGenreIdAsync(Guid genreId);
    Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(Guid genreId, bool descending, int page, int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);

    Task<PagedResult<MovieListItemVm>> GetCatalogPageAsync(
        string? keyword, Guid? genreId, bool onlyAvailable, string? sortOrder, int page, int pageSize);
    Task<Movie?> GetAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<OperationResult> CreateAsync(string name, Guid genreId);
    Task<OperationResult> UpdateAsync(int id, string name, Guid genreId);
    Task<OperationResult> DeleteAsync(int id);
}

public class MovieService(
    IMovieRepository movies,
    IGenericRepository<Genre> genres,
    ICatalogUnitOfWork unitOfWork,
    ILogger<MovieService> logger) : IMovieService
{
    // Projection partagée : EF Core ne lit que ces colonnes (pas d'entité Movie exposée).
    private static readonly Expression<Func<Movie, MovieListItemVm>> ToListItem =
        m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable);

    // N°1 : films d'un genre choisi par l'utilisateur.
    public Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName) =>
        movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .ToListAsync();

    // N°2 : tous les films, par nom croissant puis par genre.
    public Task<List<Movie>> GetAllSortedAsync() =>
        movies.Query()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    // N°3 : films par GenreId (accès simple, délégué au repository).
    public Task<List<Movie>> GetMoviesByGenreIdAsync(Guid genreId) => movies.GetByGenreAsync(genreId);

    // N°4 : films disponibles d'un genre, triés et paginés par SQL Server.
    public Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(
        Guid genreId, bool descending, int page, int pageSize)
    {
        var available = movies.Query().Where(m => m.IsAvailable && m.GenreId == genreId);
        // Id en second critère : ordre stable d'une page à l'autre pour des noms identiques.
        var sorted = descending
            ? available.OrderByDescending(m => m.Name).ThenBy(m => m.Id)
            : available.OrderBy(m => m.Name).ThenBy(m => m.Id);
        return ToPageAsync(sorted, page, pageSize);
    }

    // N°5 : projection vers un ViewModel.
    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        movies.Query().OrderBy(m => m.Name).Select(ToListItem).ToListAsync();

    // N°7 : filtres optionnels, composés dynamiquement.
    public Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable) =>
        Filter(keyword, genreId, onlyAvailable).OrderBy(m => m.Name).Select(ToListItem).ToListAsync();

    private IQueryable<Movie> Filter(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = movies.Query();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            // ToLower des deux côtés : insensible à la casse quelle que soit la collation.
            var term = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term));
        }
        if (genreId is not null) query = query.Where(m => m.GenreId == genreId);
        if (onlyAvailable) query = query.Where(m => m.IsAvailable);
        return query;
    }

    // Page catalogue : filtres de la n°7 + tri + pagination.
    public Task<PagedResult<MovieListItemVm>> GetCatalogPageAsync(
        string? keyword, Guid? genreId, bool onlyAvailable, string? sortOrder, int page, int pageSize)
    {
        var query = Filter(keyword, genreId, onlyAvailable);
        var sorted = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
            _ => query.OrderBy(m => m.Name).ThenBy(m => m.Id)
        };
        return ToPageAsync(sorted, page, pageSize);
    }

    private async Task<PagedResult<MovieListItemVm>> ToPageAsync(IQueryable<Movie> sorted, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await sorted.CountAsync();
        var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, lastPage);

        var query = sorted.Skip((page - 1) * pageSize).Take(pageSize).Select(ToListItem);
        logger.LogDebug("SQL de la page :\n{Sql}", query.ToQueryString());
        return new PagedResult<MovieListItemVm>(await query.ToListAsync(), page, pageSize, total);
    }

    public Task<Movie?> GetAsync(int id) => movies.GetWithGenreAsync(id);

    public Task<bool> ExistsAsync(int id) => movies.Query().AnyAsync(m => m.Id == id);

    public async Task<OperationResult> CreateAsync(string name, Guid genreId)
    {
        if (!await GenreExistsAsync(genreId)) return OperationResult.Fail("Sélectionnez un genre valide.");
        await movies.AddAsync(new Movie { Name = name, GenreId = genreId, IsAvailable = true });
        await unitOfWork.SaveChangesAsync();
        return OperationResult.Ok;
    }

    public async Task<OperationResult> UpdateAsync(int id, string name, Guid genreId)
    {
        if (!await GenreExistsAsync(genreId)) return OperationResult.Fail("Sélectionnez un genre valide.");
        var movie = await movies.GetByIdAsync(id);
        if (movie is null) return OperationResult.Fail("Ce film n'existe plus.");

        movie.Name = name;
        movie.GenreId = genreId;
        return await SaveAsync();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var movie = await movies.GetByIdAsync(id);
        if (movie is null) return OperationResult.Fail("Ce film n'existe plus.");
        movies.Remove(movie);
        return await SaveAsync();
    }

    private async Task<OperationResult> SaveAsync()
    {
        try
        {
            await unitOfWork.SaveChangesAsync();
            return OperationResult.Ok;
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Fail("Ce film vient d'être modifié ou loué. Rechargez la page et réessayez.");
        }
    }

    private Task<bool> GenreExistsAsync(Guid genreId) => genres.Query().AnyAsync(g => g.Id == genreId);
}
