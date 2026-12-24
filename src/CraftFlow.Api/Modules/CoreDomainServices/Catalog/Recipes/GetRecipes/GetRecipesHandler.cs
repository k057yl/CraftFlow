using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Recipes.GetRecipes;

public class GetRecipesHandler : IRequestHandler<GetRecipesQuery, Result<List<RecipeDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetRecipesHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<RecipeDto>>> Handle(GetRecipesQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.Recipes.AsNoTracking();

        if (!request.IncludeArchived)
        {
            query = query.Where(r => r.IsActive);
        }

        if (request.Module.HasValue)
        {
            query = query.Where(r => r.TargetModule == request.Module.Value);
        }

        if (request.IsSemiFinished.HasValue)
        {
            query = query.Where(r => r.Product.IsSemiFinished == request.IsSemiFinished.Value);
        }

        var recipes = await query
            .Select(r => new RecipeDto(
                r.Id,
                r.ProductId,
                r.Product.Name,
                r.Name,
                r.TargetModule,
                r.TargetOutputQuantity,
                r.IsAgingRequired,
                r.DefaultMinAgingDays,
                r.Ingredients.Select(i => new RecipeIngredientDetailDto(
                    i.RawMaterialId,
                    i.ProductId,
                    i.RawMaterial != null
                        ? i.RawMaterial.Name
                        : (i.Product != null ? i.Product.Name : string.Empty),
                    i.RawMaterial != null && i.RawMaterial.UnitOfMeasure != null
                        ? i.RawMaterial.UnitOfMeasure.Code
                        : (i.Product != null && i.Product.UnitOfMeasure != null ? i.Product.UnitOfMeasure.Code : string.Empty),
                    i.Quantity,
                    i.ProductId != null
                )).ToList(),
                !r.IsActive,
                r.TargetDurationMinutes,
                r.ReminderMinutesBeforeEnd,
                r.DefaultShelfLifeDays,
                r.DefaultOverheadPercentage,
                r.TechnologyNotes
            ))
            .ToListAsync(cancellationToken);

        return Result.Success(recipes);
    }
}