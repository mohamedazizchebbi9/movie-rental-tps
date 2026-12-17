using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Data;

namespace MovieRental.Controllers;

public class GenreController : Controller
{
    private readonly CatalogDbContext _db;

    public GenreController(CatalogDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        return View(await _db.Genres.AsNoTracking().ToListAsync());
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
        {
            return View(genre);
        }

        _db.Genres.Add(genre);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
