using System.ComponentModel.DataAnnotations;

namespace MyMvcApp.Models;

public class Customer
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
