using CraftFlow.SharedKernel.Dtos.Purchasing;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.GetSuppliers;

public sealed record GetSuppliersQuery(bool IncludeInactive = false) : IRequest<Result<List<SupplierDto>>>;