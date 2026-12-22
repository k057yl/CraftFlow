using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Result;
using Dapper;
using MediatR;
using System.Data;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.GetActiveBrewBatchesSummary;

public sealed class GetActiveBrewBatchesSummaryQueryHandler
    : IRequestHandler<GetActiveBrewBatchesSummaryQuery, Result<IEnumerable<ActiveBrewBatchSummaryDto>>>
{
    private const decimal ABV_PLATO_COEFFICIENT = 0.52m;
    private const int ABV_ROUNDING_DECIMALS = 2;

    private readonly IDbConnection _dbConnection;
    private readonly ITenantContext _tenantContext;

    public GetActiveBrewBatchesSummaryQueryHandler(IDbConnection dbConnection, ITenantContext tenantContext)
    {
        _dbConnection = dbConnection;
        _tenantContext = tenantContext;
    }

    public async Task<Result<IEnumerable<ActiveBrewBatchSummaryDto>>> Handle(
        GetActiveBrewBatchesSummaryQuery request,
        CancellationToken cancellationToken)
    {
        string sql = $"""
            SELECT 
                bb."Id" AS Id,
                bb."BatchNumber" AS BatchNumber,
                bb."RecipeName" AS RecipeName,
                bb."PlannedVolumeLiters" AS PlannedVolumeLiters,
                bb."OriginalGravityPlato" AS OriginalGravityPlato,
                bb."CurrentGravityPlato" AS CurrentGravityPlato,
                CASE 
                    WHEN bb."OriginalGravityPlato" IS NOT NULL AND bb."CurrentGravityPlato" IS NOT NULL
                        THEN GREATEST(0, ROUND((bb."OriginalGravityPlato" - bb."CurrentGravityPlato") * @AbvCoefficient, @AbvDecimals))
                    ELSE NULL
                END AS CalculatedAbv,
                bb."CurrentPh" AS CurrentPh,
                bb."FermenterInfo" AS FermenterInfo,
                bb."Stage" AS Stage,
                bb."StartedAt" AS StartedAt,
                bb."TargetDurationMinutes" AS TargetDurationMinutes,
                GREATEST(0, EXTRACT(EPOCH FROM (NOW() - bb."StartedAt")) / 60)::INT AS ElapsedMinutes,
                GREATEST(0, EXTRACT(EPOCH FROM (NOW() - bb."StartedAt")) / 86400)::INT AS DaysElapsed,
                (EXTRACT(EPOCH FROM (NOW() - bb."StartedAt")) / 60) >= bb."TargetDurationMinutes" AS IsOverdue
            FROM {DbSchemas.BREWERY}.{DbTables.BREW_BATCHES} bb
            WHERE bb."Stage"::text IN ('1', '2', 'BREWING_AND_PRIMARY', 'IN_AGING', 'BrewingAndPrimary', 'InAging')
              AND bb."TenantId" = @TenantId
            ORDER BY bb."StartedAt" DESC;
            """;

        var summary = await _dbConnection.QueryAsync<ActiveBrewBatchSummaryDto>(
            sql,
            new
            {
                TenantId = _tenantContext.TenantId,
                AbvCoefficient = ABV_PLATO_COEFFICIENT,
                AbvDecimals = ABV_ROUNDING_DECIMALS
            }
        );

        return Result.Success(summary);
    }
}