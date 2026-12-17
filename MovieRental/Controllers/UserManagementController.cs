using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UserManagementController(UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserListItemVm(u.Email!, u.City))
            .ToListAsync());
}
