using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Products.GetProducts
{
    public record GetProductsQuery : IRequest<Result<List<ProductDto>>>;
}
