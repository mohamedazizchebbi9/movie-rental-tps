using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetAsync(Guid id);
    Task CreateAsync(string name);
    Task<OperationResult> UpdateAsync(Guid id, string name);
    Task<OperationResult> DeleteAsync(Guid id);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();
}

public class GenreService(
    IGenericRepository<Genre> genres,
    IMovieRepository movies,
    ICatalogUnitOfWork unitOfWork) : IGenreService
{
    public Task<List<Genre>> GetAllAsync() => genres.Query().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetAsync(Guid id) => genres.Query().FirstOrDefaultAsync(g => g.Id == id);

    // N°6 : nombre de films par genre, genres vides compris.
    // Un GroupBy sur Movies perdrait les genres sans film : DefaultIfEmpty produit le LEFT JOIN.
    public Task<List<GenreCountVm>> GetMovieCountByGenreAsync() =>
        genres.Query()
            .SelectMany(g => g.Movies.DefaultIfEmpty(), (g, m) => new { g.Id, g.Name, MovieId = (int?)m!.Id })
            .GroupBy(x => new { x.Id, x.Name })
            .OrderByDescending(group => group.Count(x => x.MovieId != null))
            .ThenBy(group => group.Key.Name)
            .Select(group => new GenreCountVm(group.Key.Name, group.Count(x => x.MovieId != null)))
            .ToListAsync();

    // N°8 : vrai uniquement si aucun film n'appartient au genre.
    public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
        !await movies.Query().AnyAsync(m => m.GenreId == genreId);

    public async Task CreateAsync(string name)
    {
        await genres.AddAsync(new Genre { Name = name });
        await unitOfWork.SaveChangesAsync();
    }

    public async Task<OperationResult> UpdateAsync(Guid id, string name)
    {
        var genre = await genres.GetByIdAsync(id);
        if (genre is null) return OperationResult.Fail("Ce genre n'existe plus.");
        genre.Name = name;
        await unitOfWork.SaveChangesAsync();
        return OperationResult.Ok;
    }

    public async Task<OperationResult> DeleteAsync(Guid id)
    {
        const string notEmpty = "Ce genre contient encore des films : suppression impossible.";
        if (!await CanDeleteGenreAsync(id)) return OperationResult.Fail(notEmpty);

        var genre = await genres.GetByIdAsync(id);
        if (genre is null) return OperationResult.Fail("Ce genre n'existe plus.");
        genres.Remove(genre);
        try
        {
            await unitOfWork.SaveChangesAsync();
            return OperationResult.Ok;
        }
        catch (DbUpdateException)
        {
            // Un film a été ajouté entre la vérification et la suppression : la clé étrangère bloque.
            return OperationResult.Fail(notEmpty);
        }
    }
}
