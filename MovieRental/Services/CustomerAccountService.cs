using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public interface ICustomerAccountService
{
    Task<int> EnsureCustomerAsync(string userId, string? fullName = null);
}

// Lien entre un compte (IdentityDb_TP4) et son client (RentalDb_TP4), voir Q8.
public class CustomerAccountService(
    UserManager<ApplicationUser> userManager,
    IGenericRepository<Customer> customers,
    IRentalUnitOfWork unitOfWork) : ICustomerAccountService
{
    private const int StandardMembership = 1;

    // Idempotent : appelé à l'inscription, puis à chaque location. Si une écriture a échoué
    // la première fois, l'appel suivant reprend là où cela s'était arrêté.
    public async Task<int> EnsureCustomerAsync(string userId, string? fullName = null)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("Utilisateur introuvable.");

        // Recherche par UserId et non par e-mail : l'adresse n'est pas confirmée, elle ne doit
        // pas permettre de récupérer le client (et l'historique) de quelqu'un d'autre.
        var customerId = await FindIdAsync(userId) ?? await CreateAsync(user, fullName);

        if (user.CustomerId != customerId)
        {
            user.CustomerId = customerId;
            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
        return customerId;
    }

    private Task<int?> FindIdAsync(string userId) =>
        customers.Query().Where(c => c.UserId == userId).Select(c => (int?)c.Id).FirstOrDefaultAsync();

    private async Task<int> CreateAsync(ApplicationUser user, string? fullName)
    {
        var name = string.IsNullOrWhiteSpace(fullName) ? user.Email! : fullName.Trim();
        var customer = new Customer
        {
            Name = name.Length > 100 ? name[..100] : name,
            Email = user.Email,
            MembershipTypeId = StandardMembership,
            UserId = user.Id
        };
        await customers.AddAsync(customer);
        try
        {
            await unitOfWork.SaveChangesAsync();
            return customer.Id;
        }
        catch (DbUpdateException)
        {
            // Requête concurrente : l'index unique sur UserId a refusé le doublon.
            customers.Remove(customer);
            var existing = await FindIdAsync(user.Id);
            if (existing is null) throw;
            return existing.Value;
        }
    }
}
