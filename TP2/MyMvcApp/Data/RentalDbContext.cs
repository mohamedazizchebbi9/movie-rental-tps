using Microsoft.EntityFrameworkCore;
using MyMvcApp.Models;

namespace MyMvcApp.Data;

public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().ToTable("Customers", "rental");
        modelBuilder.Entity<Rental>().ToTable("Rentals", "rental");
        modelBuilder.Entity<Rental>()
            .HasOne(rental => rental.Customer)
            .WithMany(customer => customer.Rentals)
            .HasForeignKey(rental => rental.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}