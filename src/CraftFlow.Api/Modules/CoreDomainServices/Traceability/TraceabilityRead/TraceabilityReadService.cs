using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Traceability;
using Dapper;
using System.Data;

namespace CraftFlow.Api.Modules.CoreDomainServices.Traceability.TraceabilityRead;

public sealed class TraceabilityReadService
{
    private readonly IDbConnection _dbConnection;

    public TraceabilityReadService(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task<List<LookupDto>> GetRawMaterialLotsHistoryAsync(Guid tenantId)
    {
        var rows = await _dbConnection.QueryAsync<LotLookupRow>(
            TraceabilityConstants.SQL_GET_TRACEABILITY_RAW_LOTS,
            new { TenantId = tenantId });

        return rows.Select(r => new LookupDto(r.Id, r.Name)).ToList();
    }

    public async Task<List<LookupDto>> GetProductLotsHistoryAsync(Guid tenantId)
    {
        var rows = await _dbConnection.QueryAsync<LotLookupRow>(
            TraceabilityConstants.SQL_GET_TRACEABILITY_PRODUCT_LOTS,
            new { TenantId = tenantId });

        return rows.Select(r => new LookupDto(r.Id, r.Name)).ToList();
    }

    public async Task<ForwardTraceabilityDto?> GetForwardTraceabilityAsync(Guid stockLotId, Guid tenantId)
    {
        var header = await _dbConnection.QueryFirstOrDefaultAsync<ForwardTraceabilityHeader>(
            TraceabilityConstants.SQL_GET_FORWARD_HEADER,
            new
            {
                StockLotId = stockLotId,
                TenantId = tenantId,
                DefaultMaterialName = DomainConstants.Defaults.DEFAULT_MATERIAL_NAME
            });

        if (header is null) return null;

        var batchRows = (await _dbConnection.QueryAsync<ForwardBatchRow>(
            TraceabilityConstants.SQL_GET_FORWARD_BATCHES,
            new { StockLotId = stockLotId, TenantId = tenantId }))?.ToList() ?? [];

        var batches = new List<TraceabilityProductionBatchDto>();

        foreach (var row in batchRows)
        {
            if (row.ProductionBatchId == Guid.Empty) continue;

            var rawIngredients = await _dbConnection.QueryAsync<BackwardIngredientRow>(
                TraceabilityConstants.SQL_GET_BACKWARD_CONSUMED,
                new { BatchId = row.ProductionBatchId, TenantId = tenantId });

            var ingredients = rawIngredients?.Select(i => new TraceabilityIngredientDto(
                i.RawMaterialStockLotId ?? Guid.Empty,
                i.RawMaterialName ?? string.Empty,
                i.BatchNumber ?? string.Empty,
                i.QuantityUsed,
                i.UnitOfMeasure ?? string.Empty,
                i.SupplierId,
                i.SupplierName ?? string.Empty
            )).ToList() ?? [];

            var outputLotsRows = (await _dbConnection.QueryAsync<BatchOutputLotRow>(
                TraceabilityConstants.SQL_GET_BATCH_OUTPUT_LOTS,
                new { BatchId = row.ProductionBatchId, TenantId = tenantId }))?.ToList() ?? [];

            var outputLots = new List<TraceabilityProductLotDto>();

            foreach (var lot in outputLotsRows)
            {
                var customers = (await _dbConnection.QueryAsync<TraceabilityCustomerDto>(
                    TraceabilityConstants.SQL_GET_LOT_CUSTOMERS,
                    new { ProductStockLotId = lot.ProductStockLotId, TenantId = tenantId }))?.ToList() ?? [];

                decimal agingLoss = 0m;
                if (lot.AgingDays > 0 && row.ActualQuantity > 0 && lot.InitialReceivedWeight > 0 && lot.InitialReceivedWeight < row.ActualQuantity)
                {
                    agingLoss = Math.Round(((row.ActualQuantity - lot.InitialReceivedWeight) / row.ActualQuantity) * 100m, 2);
                }

                string displayLocation = FormatChamberLocation(lot.ChamberName, lot.LocationName, lot.AgingDays);

                outputLots.Add(new TraceabilityProductLotDto(
                    lot.ProductStockLotId,
                    lot.ProductName,
                    lot.ProductBatchNumber,
                    lot.CurrentStockQuantity,
                    lot.UnitOfMeasure,
                    lot.AgingDays,
                    agingLoss,
                    displayLocation,
                    customers
                ));
            }

            decimal plannedQty = row.PlannedQuantity;
            decimal actualQty = row.ActualQuantity;
            decimal yield = plannedQty > 0 ? Math.Round((actualQty / plannedQty) * 100m, 2) : 0m;
            bool hasSanitationWarning = !string.IsNullOrWhiteSpace(row.EquipmentName) && !row.LastSanitationAt.HasValue;

            batches.Add(new TraceabilityProductionBatchDto(
                row.ProductionBatchId,
                row.BatchName,
                row.BatchStatusInt,
                row.StartedAt ?? DateTime.MinValue,
                row.CompletedAt,
                plannedQty,
                actualQty,
                yield,
                row.EquipmentName,
                row.ResponsibleUserEmail,
                row.LastSanitationAt,
                hasSanitationWarning,
                row.DiscardReason,
                ingredients,
                outputLots
            ));
        }

        return new ForwardTraceabilityDto(
            header.RawMaterialStockLotId,
            header.RawMaterialBatchNumber,
            header.RawMaterialName,
            batches
        );
    }

    public async Task<BackwardTraceabilityDto?> GetBackwardTraceabilityAsync(Guid productStockLotId, Guid tenantId)
    {
        var header = await _dbConnection.QueryFirstOrDefaultAsync<BackwardHeaderRow>(
            TraceabilityConstants.SQL_GET_BACKWARD_HEADER,
            new { ProductStockLotId = productStockLotId, TenantId = tenantId });

        if (header is null) return null;

        var customers = (await _dbConnection.QueryAsync<TraceabilityCustomerDto>(
            TraceabilityConstants.SQL_GET_LOT_CUSTOMERS,
            new { ProductStockLotId = productStockLotId, TenantId = tenantId }))?.ToList() ?? [];

        TraceabilityProductionBatchDto? originBatch = null;

        if (header.ProductionBatchId.HasValue && header.ProductionBatchId.Value != Guid.Empty)
        {
            var rawIngredients = await _dbConnection.QueryAsync<BackwardIngredientRow>(
                TraceabilityConstants.SQL_GET_BACKWARD_CONSUMED,
                new { BatchId = header.ProductionBatchId.Value, TenantId = tenantId });

            var ingredients = rawIngredients?
                .Select(i => new TraceabilityIngredientDto(
                    i.RawMaterialStockLotId ?? Guid.Empty,
                    i.RawMaterialName ?? string.Empty,
                    i.BatchNumber ?? string.Empty,
                    i.QuantityUsed,
                    i.UnitOfMeasure ?? string.Empty,
                    i.SupplierId,
                    i.SupplierName ?? string.Empty
                )).ToList() ?? [];

            decimal plannedQty = header.PlannedQuantity;
            decimal brewOutputQty = header.BrewOutputQuantity;
            decimal yieldPercentage = plannedQty > 0
                ? Math.Round((brewOutputQty / plannedQty) * 100m, 2)
                : 0m;

            bool hasSanitationWarning = !string.IsNullOrWhiteSpace(header.EquipmentName) && !header.BatchLastSanitationAt.HasValue;

            originBatch = new TraceabilityProductionBatchDto(
                header.ProductionBatchId.Value,
                header.BatchName ?? string.Empty,
                header.BatchStatusInt,
                header.StartedAt ?? DateTime.MinValue,
                header.CompletedAt,
                plannedQty,
                brewOutputQty,
                yieldPercentage,
                header.EquipmentName,
                header.ResponsibleUserEmail,
                header.BatchLastSanitationAt,
                hasSanitationWarning,
                header.DiscardReason,
                ingredients,
                []
            );
        }

        decimal currentStockQty = header.CurrentStockQuantity;
        decimal receivedQty = header.ReceivedQuantity;
        decimal brewOutput = header.BrewOutputQuantity;
        int agingDays = header.AgingDays;
        decimal agingLossPercentage = 0m;

        if (agingDays > 0 && brewOutput > 0 && receivedQty > 0 && receivedQty < brewOutput)
        {
            agingLossPercentage = Math.Round(((brewOutput - receivedQty) / brewOutput) * 100m, 2);
        }

        string displayLocation = FormatChamberLocation(header.ChamberName, header.LocationName, agingDays);

        return new BackwardTraceabilityDto(
            header.SalesOrderId,
            header.CustomerId,
            header.CustomerName ?? DomainConstants.Defaults.DEFAULT_CUSTOMER_NAME,
            customers,
            header.ProductStockLotId,
            header.ProductBatchNumber ?? string.Empty,
            header.ProductName ?? string.Empty,
            currentStockQty,
            header.UnitOfMeasure ?? string.Empty,
            agingDays,
            agingLossPercentage,
            displayLocation,
            header.ChamberLastSanitationAt,
            originBatch
        );
    }

    private static string FormatChamberLocation(string? chamberName, string? locationName, int agingDays)
    {
        string chamber = chamberName ?? string.Empty;
        string location = locationName ?? string.Empty;

        string result = !string.IsNullOrWhiteSpace(location)
            ? (!string.IsNullOrWhiteSpace(chamber) ? $"{chamber} ({location})" : location)
            : chamber;

        if (agingDays == 0 && string.IsNullOrEmpty(result))
            return DomainConstants.Defaults.DEFAULT_CHAMBER_NAME;

        return result;
    }

    private sealed class LotLookupRow
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class ForwardTraceabilityHeader
    {
        public Guid RawMaterialStockLotId { get; set; }
        public string RawMaterialBatchNumber { get; set; } = string.Empty;
        public string RawMaterialName { get; set; } = string.Empty;
    }

    private sealed class ForwardBatchRow
    {
        public Guid ProductionBatchId { get; set; }
        public string BatchName { get; set; } = string.Empty;
        public int BatchStatusInt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public decimal PlannedQuantity { get; set; }
        public decimal ActualQuantity { get; set; }
        public string? EquipmentName { get; set; }
        public string? ResponsibleUserEmail { get; set; }
        public string? DiscardReason { get; set; }
        public DateTime? LastSanitationAt { get; set; }
    }

    private sealed class BatchOutputLotRow
    {
        public Guid ProductStockLotId { get; set; }
        public string ProductBatchNumber { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public decimal CurrentStockQuantity { get; set; }
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal InitialReceivedWeight { get; set; }
        public int AgingDays { get; set; }
        public string? ChamberName { get; set; }
        public string? LocationName { get; set; }
    }

    private sealed class BackwardHeaderRow
    {
        public Guid ProductStockLotId { get; set; }
        public string? ProductBatchNumber { get; set; }
        public string? ProductName { get; set; }
        public decimal CurrentStockQuantity { get; set; }
        public string? UnitOfMeasure { get; set; }
        public decimal ReceivedQuantity { get; set; }
        public Guid? ProductionBatchId { get; set; }
        public string? BatchName { get; set; }
        public int BatchStatusInt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public decimal PlannedQuantity { get; set; }
        public decimal BrewOutputQuantity { get; set; }
        public string? EquipmentName { get; set; }
        public string? ResponsibleUserEmail { get; set; }
        public string? DiscardReason { get; set; }
        public DateTime? BatchLastSanitationAt { get; set; }
        public int AgingDays { get; set; }
        public string? ChamberName { get; set; }
        public string? LocationName { get; set; }
        public DateTime? ChamberLastSanitationAt { get; set; }
        public Guid? SalesOrderId { get; set; }
        public Guid? CustomerId { get; set; }
        public string? CustomerName { get; set; }
    }

    private sealed class BackwardIngredientRow
    {
        public Guid? RawMaterialStockLotId { get; set; }
        public string? RawMaterialName { get; set; }
        public string? BatchNumber { get; set; }
        public decimal QuantityUsed { get; set; }
        public string? UnitOfMeasure { get; set; }
        public Guid? SupplierId { get; set; }
        public string? SupplierName { get; set; }
    }
}