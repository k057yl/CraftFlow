using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.UnitsOfMeasure
{
    public record GetUnitsOfMeasureQuery : IRequest<Result<List<UnitOfMeasureDto>>>;
}
