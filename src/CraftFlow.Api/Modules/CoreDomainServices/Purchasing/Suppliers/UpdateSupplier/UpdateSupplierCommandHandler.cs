using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.UpdateSupplier;

public class UpdateSupplierCommandHandler : IRequestHandler<UpdateSupplierCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public UpdateSupplierCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(UpdateSupplierCommand request, CancellationToken cancellationToken)
    {
        var supplier = await _dbContext.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken);

        if (supplier == null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Procurement.SUPPLIER_NOT_FOUND));
        }

        supplier.UpdateInfo(
            request.Name,
            request.LegalName,
            request.TaxId,
            request.Phone,
            request.Email,
            request.Address,
            request.Notes,
            request.PaymentTerms,
            request.CreditLimit,
            request.MaxOpenInvoices,
            request.BlockMode,
            request.BlockReason);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}