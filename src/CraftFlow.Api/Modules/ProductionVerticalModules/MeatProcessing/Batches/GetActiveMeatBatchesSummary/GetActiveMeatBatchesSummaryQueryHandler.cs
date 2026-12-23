using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using Dapper;
using MediatR;
using System.Data;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetActiveMeatBatchesSummary;

public sealed class GetActiveMeatBatchesSummaryQueryHandler
    : IRequestHandler<GetActiveMeatBatchesSummaryQuery, Result<IEnumerable<ActiveMeatBatchSummaryDto>>>
{
    private const decimal PERCENT_DIVISOR = 100m;
    private const int SHRINKAGE_ROUNDING_DECIMALS = 2;

    private readonly IDbConnection _dbConnection;
    private readonly ITenantContext _tenantContext;

    public GetActiveMeatBatchesSummaryQueryHandler(IDbConnection dbConnection, ITenantContext tenantContext)
    {
        _dbConnection = dbConnection;
        _tenantContext = tenantContext;
    }

    public async Task<Result<IEnumerable<ActiveMeatBatchSummaryDto>>> Handle(
        GetActiveMeatBatchesSummaryQuery request,
        CancellationToken cancellationToken)
    {
        string sql = $"""
            SELECT 
                mb."Id" AS Id,
                mb."BatchNumber" AS BatchNumber,
                mb."RecipeName" AS RecipeName,
                mb."RawMeatWeightKg" AS RawMeatWeightKg,
                mb."CurrentWeightKg" AS CurrentWeightKg,
                CASE 
                    WHEN mb."RawMeatWeightKg" > 0 AND mb."CurrentWeightKg" IS NOT NULL AND mb."CurrentWeightKg" > 0
                        THEN GREATEST(0, ROUND(((mb."RawMeatWeightKg" - mb."CurrentWeightKg") / mb."RawMeatWeightKg") * @PercentDivisor, @ShrinkageDecimals))
                    ELSE NULL
                END AS ShrinkagePercentage,
                mb."ChamberOrHookInfo" AS ChamberOrHookInfo,
                mb."Stage" AS Stage,
                mb."StartedAt" AS StartedAt,
                mb."TargetDurationMinutes" AS TargetDurationMinutes,
                GREATEST(0, EXTRACT(EPOCH FROM (NOW() - mb."StartedAt")) / 60)::INT AS ElapsedMinutes,
                GREATEST(0, EXTRACT(EPOCH FROM (NOW() - mb."StartedAt")) / 86400)::INT AS DaysElapsed,
                (EXTRACT(EPOCH FROM (NOW() - mb."StartedAt")) / 60) >= mb."TargetDurationMinutes" AS IsOverdue
            FROM {DbSchemas.MEAT_PROCESSING}.{DbTables.MEAT_BATCHES} mb
            WHERE mb."Stage"::text IN ('1', '2', 'CURING_SALTING', 'IN_AGING', 'CuringSalting', 'InAging')
              AND mb."TenantId" = @TenantId
            ORDER BY mb."StartedAt" DESC;
            """;

        var summary = await _dbConnection.QueryAsync<ActiveMeatBatchSummaryDto>(
            sql,
            new
            {
                TenantId = _tenantContext.TenantId,
                PercentDivisor = PERCENT_DIVISOR,
                ShrinkageDecimals = SHRINKAGE_ROUNDING_DECIMALS
            }
        );

        return Result.Success(summary);
    }
}