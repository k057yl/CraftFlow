using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Recipes.GetRecipes;

public record GetRecipesQuery(
    bool IncludeArchived = false,
    AppModule? Module = null,
    bool? IsSemiFinished = null
) : IRequest<Result<List<RecipeDto>>>;