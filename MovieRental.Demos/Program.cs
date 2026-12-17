using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieRental.Data;
using MovieRental.Demos;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.Services;

// Reproduit les comportements demandés par les questions du TP4 et affiche le SQL généré.
Console.OutputEncoding = Encoding.UTF8;
Guid sf = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");
Guid drame = Guid.Parse("79e6f638-d7e7-4f63-8365-f172cb925381");

await DemoHost.ResetDatabasesAsync();

Title("Q1 - GenericRepository<> enregistré en générique ouvert");
{
    var services = DemoHost.CreateServices();
    services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    ShowError(() => scope.ServiceProvider.GetRequiredService<IGenericRepository<MembershipType>>());
}

Title("Requêtes LINQ 1 à 12");
await using (var provider = DemoHost.CreateServices().BuildServiceProvider())
await using (var scope = provider.CreateAsyncScope())
{
    var movies = scope.ServiceProvider.GetRequiredService<IMovieService>();
    var genres = scope.ServiceProvider.GetRequiredService<IGenreService>();
    var rentals = scope.ServiceProvider.GetRequiredService<IRentalService>();
    var rentalDb = scope.ServiceProvider.GetRequiredService<RentalDbContext>();

    foreach (var name in new[] { "Matrix", "Dune", "Blade Runner", "Arrival" }) await movies.CreateAsync(name, sf);
    var start = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    // Historique : films 1, 1, 2 pour le client 1 ; film 1 pour le client 2.
    rentalDb.AddRange(
        new Rental { MovieId = 1, CustomerId = 1, RentedAt = start },
        new Rental { MovieId = 2, CustomerId = 1, RentedAt = start.AddDays(1) },
        new Rental { MovieId = 1, CustomerId = 1, RentedAt = start.AddDays(2) },
        new Rental { MovieId = 1, CustomerId = 2, RentedAt = start.AddDays(3) });
    await rentalDb.SaveChangesAsync();

    await Show("1. Films du genre « Science-fiction »", async () => Join((await movies.GetMoviesByGenreNameAsync("Science-fiction")).Select(m => m.Name)));
    await Show("2. Tous les films, OrderBy nom ThenBy genre", async () => Join((await movies.GetAllSortedAsync()).Select(m => $"{m.Name} [{m.Genre!.Name}]")));
    await Show("3. Films par GenreId", async () => Join((await movies.GetMoviesByGenreIdAsync(sf)).Select(m => m.Name)));
    await Show("4. Disponibles d'un genre, page 2, 3 par page", async () =>
    {
        var page = await movies.GetAvailableByGenreAsync(sf, descending: false, page: 2, pageSize: 3);
        return $"{Join(page.Items.Select(m => m.Name))} (page {page.Page}/{page.TotalPages}, {page.TotalCount} films)";
    });
    await Show("5. GetMovieListAsync", async () => Join((await movies.GetMovieListAsync()).Select(m => $"{m.Name}/{m.GenreName}/{m.IsAvailable}")));
    await Show("6. GetMovieCountByGenreAsync", async () => Join((await genres.GetMovieCountByGenreAsync()).Select(g => $"{g.GenreName}={g.MovieCount}")));
    await Show("7. SearchAsync(\"INTER\", sf, true)", async () => Join((await movies.SearchAsync("INTER", sf, true)).Select(m => m.Name)));
    await Show("8. CanDeleteGenreAsync (Drame, Science-fiction)", async () => $"{await genres.CanDeleteGenreAsync(drame)}, {await genres.CanDeleteGenreAsync(sf)}");
    await Show("9. GetLastRentalsAsync(client 1, 2)", async () => Join((await rentals.GetLastRentalsAsync(1, 2)).Select(r => $"film {r.MovieId} le {r.RentedAt:dd/MM}")));
    await Show("10. GetMostRentedMoviesAsync(2)", async () => Join((await rentals.GetMostRentedMoviesAsync(2)).Select(m => $"{m.Title}={m.RentalCount}")));
    await Show("11. GetNeverRentedMoviesAsync", async () => Join((await rentals.GetNeverRentedMoviesAsync()).Select(m => m.Name)));
    await Show("12. GetAverageRentalsPerCustomerAsync", async () => $"{await rentals.GetAverageRentalsPerCustomerAsync():0.00}");
    await Show("I.6. GetRentalHistoryAsync(client 1) : 2 requêtes", async () => Join((await rentals.GetRentalHistoryAsync(1)).Select(r => $"{r.MovieTitle} le {r.RentedAt:dd/MM}")));
}

Title("Requête n°4 : ToQueryString() et ToList() trop tôt");
await using (var provider = DemoHost.CreateServices().BuildServiceProvider())
await using (var scope = provider.CreateAsyncScope())
{
    var movies = scope.ServiceProvider.GetRequiredService<IMovieRepository>();
    var query = movies.Query().Where(m => m.IsAvailable && m.GenreId == sf)
        .OrderBy(m => m.Name).ThenBy(m => m.Id).Skip(3).Take(3).Select(m => m.Name);
    Console.WriteLine("--- Version correcte, ToQueryString() :\n" + query.ToQueryString());
    await Show("Version correcte, SQL exécuté", async () => Join(await query.ToListAsync()));

    // VOLONTAIREMENT MAUVAIS : ToList() exécute la requête tout de suite, le reste se fait en mémoire.
    await Show("Version fautive : ToList() avant Where/OrderBy/Skip/Take", () =>
    {
        var all = movies.Query().ToList();
        var page = all.Where(m => m.IsAvailable && m.GenreId == sf)
            .OrderBy(m => m.Name).ThenBy(m => m.Id).Skip(3).Take(3).Select(m => m.Name);
        return Task.FromResult($"{Join(page)} ; lignes lues en base : {all.Count}");
    });
}

Title("Q4 - join entre deux contextes, puis N+1");
await using (var provider = DemoHost.CreateServices().BuildServiceProvider())
await using (var scope = provider.CreateAsyncScope())
{
    var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    var rentalDb = scope.ServiceProvider.GetRequiredService<RentalDbContext>();
    ShowError(() => rentalDb.Rentals.Join(catalog.Movies, r => r.MovieId, m => m.Id, (r, m) => m.Name).ToList());

    DemoHost.Sql.Clear();
    foreach (var rental in await rentalDb.Rentals.AsNoTracking().ToListAsync())
        await catalog.Movies.AsNoTracking().Where(m => m.Id == rental.MovieId).Select(m => m.Name).FirstAsync();
    Console.WriteLine($"Version N+1 (une requête par location) : {DemoHost.Sql.Count} requêtes SQL pour 4 locations.");
    DemoHost.Sql.Clear();
    await scope.ServiceProvider.GetRequiredService<IRentalService>().GetAllAsync();
    Console.WriteLine($"Version retenue (WHERE Id IN ...) : {DemoHost.Sql.Count} requêtes SQL pour 4 locations.");
}

Title("Q5 - MovieService enregistré en singleton");
{
    var services = DemoHost.CreateServices();
    services.AddSingleton<IMovieService, MovieService>();
    Console.WriteLine("a) Validation des portées activée (environnement Development) :");
    ShowError(() => services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }));

    Console.WriteLine("\nb) Sans validation (environnement Production) :");
    await using var provider = services.BuildServiceProvider();
    await using var scope1 = provider.CreateAsyncScope();
    await using var scope2 = provider.CreateAsyncScope();
    var service1 = scope1.ServiceProvider.GetRequiredService<IMovieService>();
    var service2 = scope2.ServiceProvider.GetRequiredService<IMovieService>();
    Console.WriteLine($"Même instance (donc même DbContext) pour deux requêtes HTTP : {ReferenceEquals(service1, service2)}");
    try
    {
        await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            Task.Run(() => (i % 2 == 0 ? service1 : service2).GetMovieListAsync())));
        Console.WriteLine("Pas d'erreur cette fois-ci (course non déterministe).");
    }
    catch (Exception ex) { Console.WriteLine($"{ex.GetType().Name} : {ex.Message}"); }
}

Title("Q10 - deux clients louent le même film au même instant");
foreach (var withRowVersion in new[] { false, true })
{
    var movieId = withRowVersion ? 3 : 2;
    await using var provider = DemoHost.CreateServices(withRowVersion, new RendezVousInterceptor()).BuildServiceProvider();
    async Task<OperationResult> RentAs(int customerId)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IRentalService>().RentAsync(movieId, customerId);
    }

    await using var check = provider.CreateAsyncScope();
    var db = check.ServiceProvider.GetRequiredService<RentalDbContext>();
    var before = await db.Rentals.CountAsync(r => r.MovieId == movieId);
    DemoHost.Sql.Clear();
    var results = await Task.WhenAll(RentAs(1), RentAs(2));
    var created = await db.Rentals.CountAsync(r => r.MovieId == movieId) - before;

    Console.WriteLine(withRowVersion ? "\nAVEC RowVersion :" : "SANS RowVersion :");
    for (var i = 0; i < 2; i++)
        Console.WriteLine($"  client {i + 1} : {(results[i].Success ? "location acceptée" : "refus - " + results[i].Error)}");
    Console.WriteLine($"  locations créées pour ce film : {created}");
    Console.WriteLine("  UPDATE envoyé : " + Join(DemoHost.Sql.First(s => s.Contains("UPDATE [Movies]")).Split('\n').Select(l => l.Trim()), " "));
}

static void Title(string text) => Console.WriteLine($"\n{new string('=', 78)}\n{text}\n{new string('=', 78)}");

static string Join(IEnumerable<string> values, string separator = ", ") => string.Join(separator, values);

static void ShowError(Action action)
{
    try { action(); Console.WriteLine("Aucune erreur."); }
    catch (AggregateException ex)
    {
        foreach (var inner in ex.InnerExceptions.Take(1)) Console.WriteLine($"AggregateException -> {inner.GetType().Name} : {inner.Message}");
    }
    catch (Exception ex) { Console.WriteLine($"{ex.GetType().Name} : {ex.Message}"); }
}

static async Task Show(string title, Func<Task<string>> run)
{
    DemoHost.Sql.Clear();
    var result = await run();
    Console.WriteLine($"\n--- {title}\n=> {result}");
    foreach (var sql in DemoHost.Sql) Console.WriteLine("SQL> " + sql.Replace("\n", "\n     "));
}
