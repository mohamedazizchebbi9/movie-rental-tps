using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;

namespace MovieRental.Repositories;

// Implémentation unique, indépendante du contexte : elle reçoit un DbContext « abstrait ».
// Le conteneur ne sait pas lequel des contextes fournir (voir Q1), d'où les deux
// classes dérivées ci-dessous, qui fixent le contexte.
public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext Context;
    protected readonly DbSet<T> Set;

    public GenericRepository(DbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();

    // Entité suivie : c'est la méthode à utiliser avant une modification.
    public async Task<T?> GetByIdAsync(object id) => await Set.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        Set.AsNoTracking().Where(predicate).ToListAsync();

    public IQueryable<T> Query() => Set.AsNoTracking();

    public async Task AddAsync(T entity) => await Set.AddAsync(entity);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);
}

// Entités de la base catalogue (Movie, Genre).
public class CatalogRepository<T>(CatalogDbContext context) : GenericRepository<T>(context) where T : class;

// Entités de la base location (Customer, Rental, MembershipType).
public class RentalDbRepository<T>(RentalDbContext context) : GenericRepository<T>(context) where T : class;
