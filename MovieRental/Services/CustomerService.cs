using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface ICustomerService
{
    Task<List<CustomerListItemViewModel>> GetListAsync();
    Task<List<MembershipType>> GetMembershipTypesAsync();
    Task CreateAsync(Customer customer);
}

public class CustomerService(
    IGenericRepository<Customer> customers,
    IGenericRepository<MembershipType> memberships,
    IRentalUnitOfWork unitOfWork) : ICustomerService
{
    public Task<List<CustomerListItemViewModel>> GetListAsync() =>
        customers.Query()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            })
            .ToListAsync();

    public Task<List<MembershipType>> GetMembershipTypesAsync() => memberships.GetAllAsync();

    public async Task CreateAsync(Customer customer)
    {
        await customers.AddAsync(customer);
        await unitOfWork.SaveChangesAsync();
    }
}
