using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Services;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.MRP;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.Subscription;
using CraftFlow.SharedKernel.Result;
using Dapper;
using MediatR;
using System.Data;

namespace CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateRequirements;

public sealed class FlatMrpRequirementRow
{
    public Guid BatchId { get; set; }
    public string BatchName { get; set; } = string.Empty;
    public string RecipeName { get; set; } = string.Empty;
    public decimal PlannedOutputQuantity { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public Guid RawMaterialId { get; set; }
    public string RawMaterialName { get; set; } = string.Empty;
    public decimal RequiredQuantity { get; set; }
    public decimal CurrentStockQuantity { get; set; }
    public decimal OnOrderQuantity { get; set; }
}

public sealed class CalculateRequirementsQueryHandler : IRequestHandler<CalculateRequirementsQuery, Result<MrpReportDto>>
{
    private const int DRAFT_STATE = (int)BatchState.DRAFT;
    private const int PO_STATUS_DRAFT = 1;
    private const int PO_STATUS_SUBMITTED = 2;

    private static readonly AppModule[] AllModules =
    [
        AppModule.CHEESE_MAKING,
        AppModule.BREWERY,
        AppModule.MEAT_PROCESSING,
        AppModule.FERMENTATION
    ];

    private readonly IDbConnection _dbConnection;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantEntitlementService _entitlementService;

    public CalculateRequirementsQueryHandler(
        IDbConnection dbConnection,
        ITenantContext tenantContext,
        ITenantEntitlementService entitlementService)
    {
        _dbConnection = dbConnection;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
    }

    public async Task<Result<MrpReportDto>> Handle(CalculateRequirementsQuery request, CancellationToken cancellationToken)
    {
        if (request.BatchIds == null || request.BatchIds.Count == 0)
        {
            return Result.Success(new MrpReportDto(DateTime.UtcNow, [], []));
        }

        var hasMrpAccess = false;
        foreach (var module in AllModules)
        {
            if (await _entitlementService.HasModuleFeatureAsync(module, PlanFeatures.MRP_PLANNING, cancellationToken))
            {
                hasMrpAccess = true;
                break;
            }
        }

        if (!hasMrpAccess)
        {
            return Result.Failure<MrpReportDto>(Error.Forbidden(ErrorCodes.Saas.FEATURE_NOT_AVAILABLE));
        }

        const string sql = """
            WITH batch_needs AS (
                SELECT 
                    cb."Id" AS BatchId,
                    cb."Name" AS BatchName,
                    r."Name" AS RecipeName,
                    cb."PlannedOutputQuantity" AS PlannedOutputQuantity,
                    cb."StartedAt" AS ScheduledAt,
                    ri."RawMaterialId" AS RawMaterialId,
                    COALESCE(rm."Name", @UnknownMaterialName) AS RawMaterialName,
                    SUM(
                        ri."Quantity" * (
                            CASE 
                                WHEN r."TargetOutputQuantity" > 0 THEN cb."PlannedOutputQuantity" / r."TargetOutputQuantity"
                                ELSE 1.0
                            END
                        )
                    ) AS RequiredQuantity
                FROM cheese_making.cheese_batches cb
                JOIN catalog.recipes r ON r."Id" = cb."RecipeId"
                JOIN catalog.recipe_ingredients ri ON ri."RecipeId" = r."Id"
                LEFT JOIN catalog.raw_materials rm ON rm."Id" = ri."RawMaterialId"
                WHERE cb."TenantId" = @TenantId
                  AND cb."State" = @DraftState
                  AND cb."Id" = ANY(@BatchIds)
                GROUP BY cb."Id", cb."Name", r."Name", cb."PlannedOutputQuantity", cb."StartedAt", ri."RawMaterialId", rm."Name"
            ),
            material_horizon AS (
                SELECT 
                    RawMaterialId,
                    MIN(ScheduledAt) AS EarliestScheduledAt
                FROM batch_needs
                GROUP BY RawMaterialId
            ),
            stock_summary AS (
                SELECT 
                    sl."ItemId" AS RawMaterialId,
                    SUM(sl."Quantity") AS CurrentStockQuantity
                FROM inventory.stock_lots sl
                JOIN material_horizon mh ON mh.RawMaterialId = sl."ItemId"
                WHERE sl."Quantity" > 0 
                  AND sl."TenantId" = @TenantId
                  AND (sl."ExpirationDate" IS NULL OR sl."ExpirationDate" >= GREATEST(mh.EarliestScheduledAt, NOW()))
                GROUP BY sl."ItemId"
            ),
            on_order_summary AS (
                SELECT 
                    poi."RawMaterialId" AS RawMaterialId,
                    SUM(poi."Quantity") AS OnOrderQuantity
                FROM procurement.purchase_orders po
                JOIN procurement.purchase_order_items poi ON poi."PurchaseOrderId" = po."Id"
                WHERE po."TenantId" = @TenantId
                  AND po."Status" IN (@PoDraftStatus, @PoSubmittedStatus)
                GROUP BY poi."RawMaterialId"
            )
            SELECT 
                bn.BatchId AS BatchId,
                bn.BatchName AS BatchName,
                bn.RecipeName AS RecipeName,
                bn.PlannedOutputQuantity AS PlannedOutputQuantity,
                bn.ScheduledAt AS ScheduledAt,
                bn.RawMaterialId AS RawMaterialId,
                bn.RawMaterialName AS RawMaterialName,
                bn.RequiredQuantity AS RequiredQuantity,
                COALESCE(ss.CurrentStockQuantity, 0.0) AS CurrentStockQuantity,
                COALESCE(oos.OnOrderQuantity, 0.0) AS OnOrderQuantity
            FROM batch_needs bn
            LEFT JOIN stock_summary ss ON ss.RawMaterialId = bn.RawMaterialId
            LEFT JOIN on_order_summary oos ON oos.RawMaterialId = bn.RawMaterialId;
            """;

        var command = new CommandDefinition(
            sql,
            new
            {
                TenantId = _tenantContext.TenantId,
                UnknownMaterialName = DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME,
                DraftState = DRAFT_STATE,
                PoDraftStatus = PO_STATUS_DRAFT,
                PoSubmittedStatus = PO_STATUS_SUBMITTED,
                BatchIds = request.BatchIds.ToArray()
            },
            cancellationToken: cancellationToken
        );

        var rows = (await _dbConnection.QueryAsync<FlatMrpRequirementRow>(command)).ToList();

        if (rows.Count == 0)
        {
            return Result.Success(new MrpReportDto(DateTime.UtcNow, [], []));
        }

        var batchGroups = rows
            .GroupBy(r => r.BatchId)
            .Select(g =>
            {
                var first = g.First();
                return new BatchMrpGroupDto(
                    BatchId: g.Key,
                    BatchName: first.BatchName,
                    RecipeName: first.RecipeName,
                    PlannedOutputQuantity: first.PlannedOutputQuantity,
                    ScheduledAt: first.ScheduledAt,
                    Ingredients: g.Select(i =>
                    {
                        var availableTotal = i.CurrentStockQuantity + i.OnOrderQuantity;
                        return new BatchMaterialRequirementDto(
                            RawMaterialId: i.RawMaterialId,
                            RawMaterialName: i.RawMaterialName,
                            TotalRequiredQuantity: i.RequiredQuantity,
                            CurrentStockQuantity: i.CurrentStockQuantity,
                            ShortageQuantity: Math.Max(0m, i.RequiredQuantity - availableTotal)
                        );
                    }).ToList()
                );
            }).ToList();

        var summary = rows
            .GroupBy(r => r.RawMaterialId)
            .Select(g =>
            {
                var first = g.First();
                var totalReq = g.Sum(x => x.RequiredQuantity);
                var stock = first.CurrentStockQuantity;
                var onOrder = first.OnOrderQuantity;
                var availableTotal = stock + onOrder;

                return new SummaryRequirementDto(
                    RawMaterialId: g.Key,
                    RawMaterialName: first.RawMaterialName,
                    TotalRequiredQuantity: totalReq,
                    CurrentStockQuantity: stock,
                    ShortageQuantity: Math.Max(0m, totalReq - availableTotal),
                    OnOrderQuantity: onOrder
                );
            }).ToList();

        return Result.Success(new MrpReportDto(DateTime.UtcNow, batchGroups, summary));
    }
}