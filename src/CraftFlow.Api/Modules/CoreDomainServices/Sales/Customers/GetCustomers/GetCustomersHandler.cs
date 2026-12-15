using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Sales;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.GetCustomers;

public class GetCustomersHandler : IRequestHandler<GetCustomersQuery, Result<List<CustomerDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetCustomersHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<CustomerDto>>> Handle(GetCustomersQuery request, CancellationToken cancellationToken)
    {
        var customers = await _dbContext.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerDto(
                c.Id,
                c.Name,
                c.ContactPerson,
                c.Phone,
                c.Email,
                c.LegalName,
                c.TaxId,
                c.DeliveryAddress,
                c.Notes,
                c.PersonalDiscountPercentage,
                c.TotalSpentAmount))
            .ToListAsync(cancellationToken);

        return Result.Success(customers);
    }
}