using System.Linq.Expressions;

namespace MovieRental.Repositories;

// Accès aux données commun à toutes les entités EF Core.
// Aucune méthode n'appelle SaveChanges : c'est le service qui valide via l'unité de travail.
public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);

    // Point de départ (non suivi) des requêtes LINQ composées dans la couche Service.
    IQueryable<T> Query();

    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
