using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;
    public CustomerController(RentalDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        // Method 1: Include → loads the full entities
        var withInclude = _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        // Method 2: Select → projection onto a ViewModel, only the useful columns
        var withSelect = _db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

        Console.WriteLine("===== SQL avec Include =====\n" + withInclude.ToQueryString());
        Console.WriteLine("===== SQL avec Select  =====\n" + withSelect.ToQueryString());

        return View(await withSelect.ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            await LoadMembershipsAsync();
            return View(customer);
        }

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        ViewBag.Memberships = await _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToListAsync();
    }
}