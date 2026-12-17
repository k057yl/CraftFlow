using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Result;
using Dapper;
using MediatR;
using System.Data;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.GetAgingLotReadings;

public sealed class GetAgingLotReadingsQueryHandler : IRequestHandler<GetAgingLotReadingsQuery, Result<List<AgingReadingDto>>>
{
    private readonly IDbConnection _dbConnection;
    private readonly ITenantContext _tenantContext;

    public GetAgingLotReadingsQueryHandler(IDbConnection dbConnection, ITenantContext tenantContext)
    {
        _dbConnection = dbConnection;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<AgingReadingDto>>> Handle(GetAgingLotReadingsQuery request, CancellationToken cancellationToken)
    {
        const string sql = $"""
            SELECT
                ar."Id",
                ar."RecordedAt",
                ar."Temperature",
                ar."HumidityPercentage",
                ar."SampleWeightKg",
                ar."Flipped",
                ar."WashedOrBrushed",
                ar."SensoryNotes"
            FROM {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_AGING_READINGS} ar
            JOIN {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_AGING_LOTS} al ON al."Id" = ar."AgingLotId"
            WHERE ar."AgingLotId" = @LotId
              AND al."TenantId" = @TenantId
            ORDER BY ar."RecordedAt" DESC;
            """;

        var items = await _dbConnection.QueryAsync<AgingReadingDto>(
            sql,
            new { request.LotId, _tenantContext.TenantId });

        return Result.Success(items.ToList());
    }
}