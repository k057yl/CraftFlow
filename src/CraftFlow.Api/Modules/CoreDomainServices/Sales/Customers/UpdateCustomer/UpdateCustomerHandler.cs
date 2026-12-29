using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.UpdateCustomer;

public class UpdateCustomerHandler : IRequestHandler<UpdateCustomerCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;

    public UpdateCustomerHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<bool>> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (customer is null)
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        customer.Update(
            request.Name,
            request.ContactPerson,
            request.Phone,
            request.Email,
            request.LegalName,
            request.TaxId,
            request.DeliveryAddress,
            request.Notes,
            request.PersonalDiscountPercentage,
            request.Tier,
            request.Channel,
            request.PaymentTerms);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(true);
    }
}