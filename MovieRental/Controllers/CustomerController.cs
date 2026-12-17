using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize(Roles = Roles.Admin)]
public class CustomerController(ICustomerService customerService) : Controller
{
    public async Task<IActionResult> Index() => View(await customerService.GetListAsync());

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
            await LoadMembershipsAsync();
            return View(customer);
        }
        await customerService.CreateAsync(customer);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync() =>
        ViewBag.Memberships = (await customerService.GetMembershipTypesAsync())
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
}
