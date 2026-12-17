using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.Services;

namespace MovieRental.Demos;

// Catalogue sans jeton de concurrence : sert uniquement à montrer la double location (Q10).
public class UnprotectedCatalogDbContext(DbContextOptions<CatalogDbContext> options) : CatalogDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Movie>().Ignore(m => m.RowVersion);
    }
}

// Fait attendre les deux premiers SaveChanges l'un sur l'autre : les deux requêtes ont donc
// lu IsAvailable = true avant que l'une d'elles n'écrive.
public class RendezVousInterceptor : SaveChangesInterceptor
{
    private readonly TaskCompletionSource _bothArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrived;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _arrived) == 2) _bothArrived.SetResult();
        await _bothArrived.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        return result;
    }
}

public static class DemoHost
{
    private const string Server = "Server=(localdb)\\mssqllocaldb;Trusted_Connection=True;TrustServerCertificate=True;Database=";

    // SQL réellement envoyé à SQL Server.
    public static readonly List<string> Sql = new();

    // Mêmes enregistrements que Program.cs, sur des bases de démonstration séparées.
    public static ServiceCollection CreateServices(bool withRowVersion = true, IInterceptor? catalogInterceptor = null)
    {
        var catalog = new DbContextOptionsBuilder<CatalogDbContext>().UseSqlServer(Server + "CinemaDb_TP4_Demo");
        if (catalogInterceptor is not null) catalog.AddInterceptors(catalogInterceptor);
        var rental = new DbContextOptionsBuilder<RentalDbContext>().UseSqlServer(Server + "RentalDb_TP4_Demo",
            o => o.MigrationsHistoryTable("__EFMigrationsHistory", "rental"));
        foreach (var options in new DbContextOptionsBuilder[] { catalog, rental })
            options.LogTo((id, _) => id == RelationalEventId.CommandExecuted,
                data => { lock (Sql) Sql.Add(((CommandEventData)data).Command.CommandText); });

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<CatalogDbContext>(_ => withRowVersion
            ? new CatalogDbContext(catalog.Options)
            : new UnprotectedCatalogDbContext(catalog.Options));
        services.AddScoped(_ => new RentalDbContext(rental.Options));
        services.AddScoped<IGenericRepository<Genre>, CatalogRepository<Genre>>();
        services.AddScoped<IMovieRepository, MovieRepository>();
        services.AddScoped<IGenericRepository<Customer>, RentalDbRepository<Customer>>();
        services.AddScoped<IGenericRepository<Rental>, RentalDbRepository<Rental>>();
        services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
        services.AddScoped<IRentalUnitOfWork, RentalUnitOfWork>();
        services.AddScoped<IMovieService, MovieService>();
        services.AddScoped<IGenreService, GenreService>();
        services.AddScoped<IRentalService, RentalService>();
        return services;
    }

    public static async Task ResetDatabasesAsync()
    {
        await using var provider = CreateServices().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var rentals = scope.ServiceProvider.GetRequiredService<RentalDbContext>();
        await catalog.Database.EnsureDeletedAsync();
        await rentals.Database.EnsureDeletedAsync();
        await catalog.Database.MigrateAsync();
        await rentals.Database.MigrateAsync();
    }
}
