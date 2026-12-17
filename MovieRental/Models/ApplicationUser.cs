using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MovieRental.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string City { get; set; } = "";

    // Référence « logique » vers Customer (base RentalDb_TP4). SQL Server n'accepte pas de clé
    // étrangère entre deux bases : c'est CustomerAccountService qui garantit la cohérence.
    // Null tant que le client n'a pas été créé.
    public int? CustomerId { get; set; }
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}
