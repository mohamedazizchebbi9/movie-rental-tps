using MovieRental.Data;

namespace MovieRental.Repositories;

// Une unité de travail par base : il n'existe pas de transaction commune aux deux.
public interface ICatalogUnitOfWork
{
    Task<int> SaveChangesAsync();
}

public interface IRentalUnitOfWork
{
    Task<int> SaveChangesAsync();
}

public class CatalogUnitOfWork(CatalogDbContext context) : ICatalogUnitOfWork
{
    public Task<int> SaveChangesAsync() => context.SaveChangesAsync();
}

public class RentalUnitOfWork(RentalDbContext context) : IRentalUnitOfWork
{
    public Task<int> SaveChangesAsync() => context.SaveChangesAsync();
}
