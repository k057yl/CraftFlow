using CraftFlow.SharedKernel.Dtos.Supplier;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Procurement.Suppliers.GetSuppliers;

public sealed record GetSuppliersQuery(bool IncludeInactive = false) : IRequest<Result<List<SupplierDto>>>;