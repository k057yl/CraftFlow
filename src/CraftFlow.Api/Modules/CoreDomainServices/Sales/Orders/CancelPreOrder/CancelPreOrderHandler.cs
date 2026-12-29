using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.CancelPreOrder;
public sealed class CancelPreOrderHandler : IRequestHandler<CancelPreOrderCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;

    public CancelPreOrderHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<bool>> Handle(CancelPreOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.SalesOrders
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (order is null)
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        order.Cancel();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(true);
    }
}