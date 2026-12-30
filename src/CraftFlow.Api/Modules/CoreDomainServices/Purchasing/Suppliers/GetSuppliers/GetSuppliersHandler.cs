using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Purchasing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.GetSuppliers;

public sealed class GetSuppliersHandler : IRequestHandler<GetSuppliersQuery, Result<List<SupplierDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetSuppliersHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<SupplierDto>>> Handle(GetSuppliersQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.Suppliers.AsNoTracking();

        if (!request.IncludeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        var suppliers = await query
            .OrderBy(s => s.Name)
            .Select(s => new SupplierDto(
                s.Id,
                s.Name,
                s.LegalName,
                s.TaxId,
                s.Phone,
                s.Email,
                s.Address,
                s.Notes,
                s.IsActive,
                s.PaymentTerms,
                s.DebtAmount,
                s.CreditLimit,
                s.OpenInvoicesCount,
                s.MaxOpenInvoices,
                s.BlockMode,
                s.BlockReason))
            .ToListAsync(cancellationToken);

        return Result.Success(suppliers);
    }
}