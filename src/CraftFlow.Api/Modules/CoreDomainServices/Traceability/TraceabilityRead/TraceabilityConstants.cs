using CraftFlow.Api.Core.Constants;

namespace CraftFlow.Api.Modules.CoreDomainServices.Traceability.TraceabilityRead;

public static class TraceabilityConstants
{
    private const string DEFAULT_MATERIAL_NAME = "N/A";
    private const string DEFAULT_BATCH_NUMBER = "N/N";
    private const string NOT_AVAILABLE = "N/A";

    public const string SQL_GET_TRACEABILITY_RAW_LOTS = $"""
        SELECT 
            sl."Id" AS Id,
            COALESCE(rm."Name", p."Name", '{DEFAULT_MATERIAL_NAME}') || 
            ' — ' || COALESCE(sl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') || 
            ' (' || TO_CHAR(sl."CreatedDate", 'DD.MM.YYYY') || ', ' || ROUND(sl."Quantity", 2)::text || ' ' || COALESCE(uom."Code", '') || ')' AS Name,
            sl."CreatedDate" AS SortDate
        FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} sl
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.RAW_MATERIALS} rm ON rm."Id" = sl."ItemId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = sl."ItemId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = sl."UnitOfMeasureId"
        WHERE sl."TenantId" = @TenantId
          AND (
              rm."Id" IS NOT NULL
              OR EXISTS (SELECT 1 FROM {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_CONSUMED_INGREDIENTS} ci WHERE ci."StockLotId" = sl."Id")
              OR EXISTS (SELECT 1 FROM {DbSchemas.FERMENTATION}.{DbTables.FERMENTATION_CONSUMED_INGREDIENTS} fci WHERE fci."StockLotId" = sl."Id")
              OR EXISTS (SELECT 1 FROM {DbSchemas.BREWERY}.{DbTables.BREW_CONSUMED_INGREDIENTS} bci WHERE bci."StockLotId" = sl."Id")
              OR EXISTS (SELECT 1 FROM {DbSchemas.MEAT_PROCESSING}.{DbTables.MEAT_CONSUMED_INGREDIENTS} mci WHERE mci."StockLotId" = sl."Id")
          )
        ORDER BY SortDate DESC;
        """;

    public const string SQL_GET_TRACEABILITY_PRODUCT_LOTS = $"""
        SELECT 
            sl."Id" AS Id,
            COALESCE(p."Name", '{DEFAULT_MATERIAL_NAME}') || 
            ' — ' || COALESCE(sl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') || 
            ' (' || TO_CHAR(sl."CreatedDate", 'DD.MM.YYYY') || ', ' || ROUND(sl."Quantity", 2)::text || ' ' || COALESCE(uom."Code", '') || ')' AS Name
        FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} sl
        JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = sl."ItemId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = sl."UnitOfMeasureId"
        WHERE sl."TenantId" = @TenantId
        ORDER BY sl."CreatedDate" DESC;
        """;

    public const string SQL_GET_FORWARD_HEADER = $"""
        SELECT 
            sl."Id" AS RawMaterialStockLotId,
            COALESCE(sl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') AS RawMaterialBatchNumber,
            COALESCE(rm."Name", p."Name", @DefaultMaterialName) AS RawMaterialName,
            sl."Quantity" AS CurrentStockQuantity,
            COALESCE(
                NULLIF((
                    SELECT SUM(sli."CurrentWeight")
                    FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOT_ITEMS} sli
                    WHERE sli."StockLotId" = sl."Id"
                ), 0),
                sl."Quantity" + COALESCE((
                    SELECT SUM(q) FROM (
                        SELECT "Quantity" AS q FROM {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_CONSUMED_INGREDIENTS} WHERE "StockLotId" = sl."Id"
                        UNION ALL
                        SELECT "Quantity" AS q FROM {DbSchemas.FERMENTATION}.{DbTables.FERMENTATION_CONSUMED_INGREDIENTS} WHERE "StockLotId" = sl."Id"
                        UNION ALL
                        SELECT "Quantity" AS q FROM {DbSchemas.BREWERY}.{DbTables.BREW_CONSUMED_INGREDIENTS} WHERE "StockLotId" = sl."Id"
                        UNION ALL
                        SELECT "Quantity" AS q FROM {DbSchemas.MEAT_PROCESSING}.{DbTables.MEAT_CONSUMED_INGREDIENTS} WHERE "StockLotId" = sl."Id"
                    ) used_all
                ), 0)
            ) AS InitialQuantity,
            COALESCE(uom."Code", '') AS UnitOfMeasure,
            sup."Id" AS SupplierId,
            COALESCE(sup."Name", '{NOT_AVAILABLE}') AS SupplierName,
            COALESCE(w."Name", '{NOT_AVAILABLE}') AS WarehouseName,
            sl."CreatedDate" AS ReceivedDate,
            sl."ExpirationDate" AS ExpirationDate,
            (sl."ProductionBatchId" IS NOT NULL OR (rm."Id" IS NULL AND p."Id" IS NOT NULL)) AS IsSemiFinished
        FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} sl
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.RAW_MATERIALS} rm ON rm."Id" = sl."ItemId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = sl."ItemId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = sl."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.PURCHASING}.{DbTables.SUPPLIERS} sup ON sup."Id" = sl."SupplierId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.WAREHOUSES} w ON w."Id" = sl."WarehouseId"
        WHERE sl."Id" = @StockLotId AND sl."TenantId" = @TenantId
        LIMIT 1;
        """;

    public const string SQL_GET_FORWARD_BATCHES = $"""
        SELECT DISTINCT
            pb."Id" AS ProductionBatchId,
            COALESCE(pb."Name", UPPER(LEFT(pb."Id"::text, 8))) AS BatchName,
            pb."State" AS BatchStatusInt,
            pb."StartedAt" AS StartedAt,
            pb."CompletedAt" AS CompletedAt,
            COALESCE(pb."PlannedOutputQuantity", 0) AS PlannedQuantity,
            COALESCE(pb."ActualOutputQuantity", 0) AS ActualQuantity,
            sloc."Name" AS EquipmentName,
            u."Email" AS ResponsibleUserEmail,
            pb."DiscardReason" AS DiscardReason,
            (
                SELECT MAX(slog."CompletedAt")
                FROM {DbSchemas.SANITATION}.{DbTables.SANITATION_LOGS} slog
                WHERE slog."TenantId" = @TenantId
                  AND slog."TargetId" = pb."EquipmentLocationId"
                  AND slog."IsPassed" = TRUE
                  AND slog."CompletedAt" <= pb."StartedAt"
            ) AS LastSanitationAt
        FROM {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_CONSUMED_INGREDIENTS} ci
        JOIN {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_BATCHES} pb ON pb."Id" = ci."CheeseBatchId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} sloc ON sloc."Id" = pb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.ACCOUNTS}.{DbTables.USERS} u ON u."Id" = pb."ResponsibleUserId"
        WHERE (ci."StockLotId" = @StockLotId OR ci."RawMaterialId" = @StockLotId) 
          AND pb."TenantId" = @TenantId

        UNION ALL

        SELECT DISTINCT
            fb."Id" AS ProductionBatchId,
            COALESCE(fb."BatchNumber", UPPER(LEFT(fb."Id"::text, 8))) AS BatchName,
            CASE fb."Stage"
                WHEN 'COMPLETED' THEN 2
                WHEN 'DISCARDED' THEN 5
                ELSE 1
            END AS BatchStatusInt,
            fb."StartedAt" AS StartedAt,
            fb."CompletedAt" AS CompletedAt,
            COALESCE(fb."SubstrateWeightKg", 0) AS PlannedQuantity,
            COALESCE(fb."ActualOutputQuantity", 0) AS ActualQuantity,
            sloc."Name" AS EquipmentName,
            u."Email" AS ResponsibleUserEmail,
            fb."DiscardReason" AS DiscardReason,
            (
                SELECT MAX(slog."CompletedAt")
                FROM {DbSchemas.SANITATION}.{DbTables.SANITATION_LOGS} slog
                WHERE slog."TenantId" = @TenantId
                  AND slog."TargetId" = fb."EquipmentLocationId"
                  AND slog."IsPassed" = TRUE
                  AND slog."CompletedAt" <= fb."StartedAt"
            ) AS LastSanitationAt
        FROM {DbSchemas.FERMENTATION}.{DbTables.FERMENTATION_CONSUMED_INGREDIENTS} fci
        JOIN {DbSchemas.FERMENTATION}.{DbTables.FERMENTATION_BATCHES} fb ON fb."Id" = fci."FermentationBatchId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} sloc ON sloc."Id" = fb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.ACCOUNTS}.{DbTables.USERS} u ON u."Id" = fb."ResponsibleUserId"
        WHERE (fci."StockLotId" = @StockLotId OR fci."RawMaterialId" = @StockLotId)
          AND fb."TenantId" = @TenantId

        UNION ALL

        SELECT DISTINCT
            bb."Id" AS ProductionBatchId,
            COALESCE(bb."BatchNumber", UPPER(LEFT(bb."Id"::text, 8))) AS BatchName,
            CASE bb."Stage"
                WHEN 'COMPLETED' THEN 2
                WHEN 'DISCARDED' THEN 5
                ELSE 1
            END AS BatchStatusInt,
            bb."StartedAt" AS StartedAt,
            bb."CompletedAt" AS CompletedAt,
            COALESCE(bb."PlannedVolumeLiters", 0) AS PlannedQuantity,
            COALESCE(bb."ActualOutputQuantity", 0) AS ActualQuantity,
            sloc."Name" AS EquipmentName,
            u."Email" AS ResponsibleUserEmail,
            bb."DiscardReason" AS DiscardReason,
            (
                SELECT MAX(slog."CompletedAt")
                FROM {DbSchemas.SANITATION}.{DbTables.SANITATION_LOGS} slog
                WHERE slog."TenantId" = @TenantId
                  AND slog."TargetId" = bb."EquipmentLocationId"
                  AND slog."IsPassed" = TRUE
                  AND slog."CompletedAt" <= bb."StartedAt"
            ) AS LastSanitationAt
        FROM {DbSchemas.BREWERY}.{DbTables.BREW_CONSUMED_INGREDIENTS} bci
        JOIN {DbSchemas.BREWERY}.{DbTables.BREW_BATCHES} bb ON bb."Id" = bci."BrewBatchId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} sloc ON sloc."Id" = bb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.ACCOUNTS}.{DbTables.USERS} u ON u."Id" = bb."ResponsibleUserId"
        WHERE (bci."StockLotId" = @StockLotId OR bci."RawMaterialId" = @StockLotId)
          AND bb."TenantId" = @TenantId

        UNION ALL

        SELECT DISTINCT
            mb."Id" AS ProductionBatchId,
            COALESCE(mb."BatchNumber", UPPER(LEFT(mb."Id"::text, 8))) AS BatchName,
            CASE mb."Stage"
                WHEN 'COMPLETED' THEN 2
                WHEN 'DISCARDED' THEN 5
                ELSE 1
            END AS BatchStatusInt,
            mb."StartedAt" AS StartedAt,
            mb."CompletedAt" AS CompletedAt,
            COALESCE(mb."RawMeatWeightKg", 0) AS PlannedQuantity,
            COALESCE(mb."ActualOutputQuantity", 0) AS ActualQuantity,
            sloc."Name" AS EquipmentName,
            u."Email" AS ResponsibleUserEmail,
            mb."DiscardReason" AS DiscardReason,
            (
                SELECT MAX(slog."CompletedAt")
                FROM {DbSchemas.SANITATION}.{DbTables.SANITATION_LOGS} slog
                WHERE slog."TenantId" = @TenantId
                  AND slog."TargetId" = mb."EquipmentLocationId"
                  AND slog."IsPassed" = TRUE
                  AND slog."CompletedAt" <= mb."StartedAt"
            ) AS LastSanitationAt
        FROM {DbSchemas.MEAT_PROCESSING}.{DbTables.MEAT_CONSUMED_INGREDIENTS} mci
        JOIN {DbSchemas.MEAT_PROCESSING}.{DbTables.MEAT_BATCHES} mb ON mb."Id" = mci."MeatBatchId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} sloc ON sloc."Id" = mb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.ACCOUNTS}.{DbTables.USERS} u ON u."Id" = mb."ResponsibleUserId"
        WHERE (mci."StockLotId" = @StockLotId OR mci."RawMaterialId" = @StockLotId)
          AND mb."TenantId" = @TenantId;
        """;

    public const string SQL_GET_BATCH_OUTPUT_LOTS = $"""
        SELECT 
            tl."Id" AS ProductStockLotId,
            COALESCE(tl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') AS ProductBatchNumber,
            COALESCE(p."Name", '{DEFAULT_MATERIAL_NAME}') AS ProductName,
            tl."Quantity" AS CurrentStockQuantity,
            COALESCE(uom."Code", '') AS UnitOfMeasure,
            COALESCE((
                SELECT SUM(sli."CurrentWeight")
                FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOT_ITEMS} sli
                WHERE sli."StockLotId" = tl."Id"
            ), 0) AS InitialReceivedWeight,
            COALESCE(
                EXTRACT(DAY FROM (COALESCE(al."ActualReleaseDate", NOW()) - al."PlacedAt"))::integer,
                EXTRACT(DAY FROM (COALESCE(bal."ActualReleaseDate", NOW()) - bal."PlacedAt"))::integer,
                0
            ) AS AgingDays,
            COALESCE(ach."Name", bach."Name") AS ChamberName,
            COALESCE(sloc."Name", bsloc."Name") AS LocationName
        FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} tl
        JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = tl."ItemId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = tl."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_AGING_LOTS} al ON al."ProductionBatchId" = tl."ProductionBatchId"
        LEFT JOIN {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_AGING_CHAMBERS} ach ON ach."Id" = al."AgingChamberId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} sloc ON sloc."Id" = al."StorageLocationId"
        LEFT JOIN {DbSchemas.BREWERY}.{DbTables.BREW_AGING_LOTS} bal ON bal."ProductionBatchId" = tl."ProductionBatchId"
        LEFT JOIN {DbSchemas.BREWERY}.{DbTables.BREW_AGING_CHAMBERS} bach ON bach."Id" = bal."AgingChamberId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} bsloc ON bsloc."Id" = bal."StorageLocationId"
        WHERE tl."ProductionBatchId" = @BatchId AND tl."TenantId" = @TenantId;
        """;

    public const string SQL_GET_LOT_CUSTOMERS = $"""
        SELECT 
            c."Id" AS CustomerId,
            c."Name" AS CustomerName,
            so."Id" AS SalesOrderId,
            COALESCE(SUM(soi."Quantity"), 0) AS QuantityShipped
        FROM {DbSchemas.SALES}.{DbTables.SALES_ORDER_ITEMS} soi
        JOIN {DbSchemas.SALES}.{DbTables.SALES_ORDERS} so ON so."Id" = soi."SalesOrderId"
        JOIN {DbSchemas.SALES}.{DbTables.CUSTOMERS} c ON c."Id" = so."CustomerId"
        WHERE soi."StockLotId" = @ProductStockLotId AND so."TenantId" = @TenantId
        GROUP BY c."Id", c."Name", so."Id";
        """;

    public const string SQL_GET_BACKWARD_HEADER = $"""
        WITH target_lot AS (
            SELECT "Id", "TenantId", "WarehouseId", "ItemId", "UnitOfMeasureId", "ProductionBatchId", "BatchNumber", "Quantity", "UnitsCount", "CreatedDate", "ExpirationDate"
            FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS}
            WHERE "Id" = @ProductStockLotId AND "TenantId" = @TenantId
        ),
        lot_items_total AS (
            SELECT "StockLotId", COALESCE(SUM("CurrentWeight"), 0) AS InitialReceivedWeight
            FROM {DbSchemas.INVENTORY}.{DbTables.STOCK_LOT_ITEMS}
            WHERE "StockLotId" = @ProductStockLotId
            GROUP BY "StockLotId"
        ),
        lot_sales AS (
            SELECT 
                soi."StockLotId",
                MIN(so."Id"::text)::uuid AS FirstSalesOrderId,
                MIN(c."Id"::text)::uuid AS FirstCustomerId,
                STRING_AGG(DISTINCT c."Name", ', ') AS AllCustomerNames
            FROM {DbSchemas.SALES}.{DbTables.SALES_ORDER_ITEMS} soi
            JOIN {DbSchemas.SALES}.{DbTables.SALES_ORDERS} so ON so."Id" = soi."SalesOrderId"
            JOIN {DbSchemas.SALES}.{DbTables.CUSTOMERS} c ON c."Id" = so."CustomerId"
            WHERE soi."StockLotId" = @ProductStockLotId
            GROUP BY soi."StockLotId"
        )
        SELECT 
            tl."Id" AS ProductStockLotId,
            COALESCE(tl."BatchNumber", pb."Name", fb."BatchNumber", bb."BatchNumber", mb."BatchNumber", '{DEFAULT_BATCH_NUMBER}') AS ProductBatchNumber,
            COALESCE(p."Name", '{DEFAULT_MATERIAL_NAME}') AS ProductName,
            tl."Quantity" AS CurrentStockQuantity,
            tl."UnitsCount" AS UnitsCount,
            tl."CreatedDate" AS CreatedDate,
            tl."ExpirationDate" AS ExpirationDate,
            COALESCE(w."Name", '{NOT_AVAILABLE}') AS WarehouseName,
            COALESCE(uom."Code", '') AS UnitOfMeasure,
            CASE 
                WHEN COALESCE(lit.InitialReceivedWeight, 0) > 0 THEN lit.InitialReceivedWeight
                WHEN COALESCE(pb."ActualOutputQuantity", fb."ActualOutputQuantity", bb."ActualOutputQuantity", mb."ActualOutputQuantity", 0) > 0
                    THEN COALESCE(pb."ActualOutputQuantity", fb."ActualOutputQuantity", bb."ActualOutputQuantity", mb."ActualOutputQuantity", 0)
                ELSE tl."Quantity"
            END AS ReceivedQuantity,
            COALESCE(pb."Id", fb."Id", bb."Id", mb."Id") AS ProductionBatchId,
            COALESCE(pb."Name", fb."BatchNumber", bb."BatchNumber", mb."BatchNumber", UPPER(LEFT(COALESCE(pb."Id", fb."Id", bb."Id", mb."Id")::text, 8))) AS BatchName,
            COALESCE(
                pb."State",
                CASE
                    WHEN fb."Id" IS NOT NULL THEN CASE fb."Stage"
                        WHEN 'COMPLETED' THEN 2
                        WHEN 'DISCARDED' THEN 5
                        ELSE 1
                    END
                    WHEN bb."Id" IS NOT NULL THEN CASE bb."Stage"
                        WHEN 'COMPLETED' THEN 2
                        WHEN 'DISCARDED' THEN 5
                        ELSE 1
                    END
                    WHEN mb."Id" IS NOT NULL THEN CASE mb."Stage"
                        WHEN 'COMPLETED' THEN 2
                        WHEN 'DISCARDED' THEN 5
                        ELSE 1
                    END
                    ELSE NULL
                END,
                0
            ) AS BatchStatusInt,
            COALESCE(pb."StartedAt", fb."StartedAt", bb."StartedAt", mb."StartedAt") AS StartedAt,
            COALESCE(pb."CompletedAt", fb."CompletedAt", bb."CompletedAt", mb."CompletedAt") AS CompletedAt,
            COALESCE(pb."PlannedOutputQuantity", fb."SubstrateWeightKg", bb."PlannedVolumeLiters", mb."RawMeatWeightKg", 0) AS PlannedQuantity,
            COALESCE(pb."ActualOutputQuantity", fb."ActualOutputQuantity", bb."ActualOutputQuantity", mb."ActualOutputQuantity", 0) AS BrewOutputQuantity,
            COALESCE(pb_loc."Name", fb_loc."Name", bb_loc."Name", mb_loc."Name") AS EquipmentName,
            u."Email" AS ResponsibleUserEmail,
            COALESCE(pb."DiscardReason", fb."DiscardReason", bb."DiscardReason", mb."DiscardReason") AS DiscardReason,
            (
                SELECT MAX(slog."CompletedAt")
                FROM {DbSchemas.SANITATION}.{DbTables.SANITATION_LOGS} slog
                WHERE slog."TenantId" = @TenantId
                  AND slog."TargetId" = COALESCE(pb."EquipmentLocationId", fb."EquipmentLocationId", bb."EquipmentLocationId", mb."EquipmentLocationId")
                  AND slog."IsPassed" = TRUE
                  AND slog."CompletedAt" <= COALESCE(pb."StartedAt", fb."StartedAt", bb."StartedAt", mb."StartedAt")
            ) AS BatchLastSanitationAt,
            COALESCE(
                EXTRACT(DAY FROM (COALESCE(al."ActualReleaseDate", NOW()) - al."PlacedAt"))::integer,
                EXTRACT(DAY FROM (COALESCE(bal."ActualReleaseDate", NOW()) - bal."PlacedAt"))::integer,
                0
            ) AS AgingDays,
            COALESCE(ach."Name", bach."Name") AS ChamberName,
            COALESCE(sloc."Name", bsloc."Name") AS LocationName,
            (
                SELECT MAX(slog."CompletedAt")
                FROM {DbSchemas.SANITATION}.{DbTables.SANITATION_LOGS} slog
                WHERE slog."TenantId" = @TenantId
                  AND slog."TargetId" = COALESCE(al."AgingChamberId", bal."AgingChamberId")
                  AND slog."IsPassed" = TRUE
            ) AS ChamberLastSanitationAt,
            ls.FirstSalesOrderId AS SalesOrderId,
            ls.FirstCustomerId AS CustomerId,
            ls.AllCustomerNames AS CustomerName
        FROM target_lot tl
        LEFT JOIN lot_items_total lit ON lit."StockLotId" = tl."Id"
        LEFT JOIN lot_sales ls ON ls."StockLotId" = tl."Id"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.WAREHOUSES} w ON w."Id" = tl."WarehouseId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = tl."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_BATCHES} pb ON pb."Id" = tl."ProductionBatchId"
        LEFT JOIN {DbSchemas.FERMENTATION}.{DbTables.FERMENTATION_BATCHES} fb ON fb."Id" = tl."ProductionBatchId"
        LEFT JOIN {DbSchemas.BREWERY}.{DbTables.BREW_BATCHES} bb ON bb."Id" = tl."ProductionBatchId"
        LEFT JOIN {DbSchemas.MEAT_PROCESSING}.{DbTables.MEAT_BATCHES} mb ON mb."Id" = tl."ProductionBatchId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} pb_loc ON pb_loc."Id" = pb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} fb_loc ON fb_loc."Id" = fb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} bb_loc ON bb_loc."Id" = bb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} mb_loc ON mb_loc."Id" = mb."EquipmentLocationId"
        LEFT JOIN {DbSchemas.ACCOUNTS}.{DbTables.USERS} u ON u."Id" = COALESCE(pb."ResponsibleUserId", fb."ResponsibleUserId", bb."ResponsibleUserId", mb."ResponsibleUserId")
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = tl."ItemId"
        LEFT JOIN {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_AGING_LOTS} al ON al."ProductionBatchId" = pb."Id"
        LEFT JOIN {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_AGING_CHAMBERS} ach ON ach."Id" = al."AgingChamberId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} sloc ON sloc."Id" = al."StorageLocationId"
        LEFT JOIN {DbSchemas.BREWERY}.{DbTables.BREW_AGING_LOTS} bal ON bal."ProductionBatchId" = bb."Id"
        LEFT JOIN {DbSchemas.BREWERY}.{DbTables.BREW_AGING_CHAMBERS} bach ON bach."Id" = bal."AgingChamberId"
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STORAGE_LOCATIONS} bsloc ON bsloc."Id" = bal."StorageLocationId"
        ORDER BY COALESCE(al."PlacedAt", bal."PlacedAt") DESC NULLS LAST
        LIMIT 1;
        """;

    public const string SQL_GET_BACKWARD_CONSUMED = $"""
        SELECT 
            COALESCE(rm_sl."Id", ci."StockLotId", ci."RawMaterialId") AS RawMaterialStockLotId,
            COALESCE(rm."Name", p."Name", '{DEFAULT_MATERIAL_NAME}') AS RawMaterialName,
            COALESCE(rm_sl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') AS BatchNumber,
            ci."Quantity" AS QuantityUsed,
            COALESCE(uom."Code", puom."Code", '') AS UnitOfMeasure,
            sup."Id" AS SupplierId,
            COALESCE(sup."Name", '{NOT_AVAILABLE}') AS SupplierName
        FROM {DbSchemas.CHEESE_MAKING}.{DbTables.CHEESE_CONSUMED_INGREDIENTS} ci
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} rm_sl ON rm_sl."Id" = ci."StockLotId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.RAW_MATERIALS} rm ON rm."Id" = ci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = rm."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = ci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} puom ON puom."Id" = p."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.PURCHASING}.{DbTables.SUPPLIERS} sup ON sup."Id" = rm_sl."SupplierId"
        WHERE ci."CheeseBatchId" = @BatchId AND ci."TenantId" = @TenantId

        UNION ALL

        SELECT 
            COALESCE(rm_sl."Id", fci."StockLotId", fci."RawMaterialId") AS RawMaterialStockLotId,
            COALESCE(rm."Name", p."Name", '{DEFAULT_MATERIAL_NAME}') AS RawMaterialName,
            COALESCE(rm_sl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') AS BatchNumber,
            fci."Quantity" AS QuantityUsed,
            COALESCE(uom."Code", puom."Code", '') AS UnitOfMeasure,
            sup."Id" AS SupplierId,
            COALESCE(sup."Name", '{NOT_AVAILABLE}') AS SupplierName
        FROM {DbSchemas.FERMENTATION}.{DbTables.FERMENTATION_CONSUMED_INGREDIENTS} fci
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} rm_sl ON rm_sl."Id" = fci."StockLotId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.RAW_MATERIALS} rm ON rm."Id" = fci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = rm."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = fci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} puom ON puom."Id" = p."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.PURCHASING}.{DbTables.SUPPLIERS} sup ON sup."Id" = rm_sl."SupplierId"
        WHERE fci."FermentationBatchId" = @BatchId AND fci."TenantId" = @TenantId

        UNION ALL

        SELECT 
            COALESCE(rm_sl."Id", bci."StockLotId", bci."RawMaterialId") AS RawMaterialStockLotId,
            COALESCE(rm."Name", p."Name", '{DEFAULT_MATERIAL_NAME}') AS RawMaterialName,
            COALESCE(rm_sl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') AS BatchNumber,
            bci."Quantity" AS QuantityUsed,
            COALESCE(uom."Code", puom."Code", '') AS UnitOfMeasure,
            sup."Id" AS SupplierId,
            COALESCE(sup."Name", '{NOT_AVAILABLE}') AS SupplierName
        FROM {DbSchemas.BREWERY}.{DbTables.BREW_CONSUMED_INGREDIENTS} bci
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} rm_sl ON rm_sl."Id" = bci."StockLotId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.RAW_MATERIALS} rm ON rm."Id" = bci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = rm."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = bci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} puom ON puom."Id" = p."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.PURCHASING}.{DbTables.SUPPLIERS} sup ON sup."Id" = rm_sl."SupplierId"
        WHERE bci."BrewBatchId" = @BatchId AND bci."TenantId" = @TenantId

        UNION ALL

        SELECT 
            COALESCE(rm_sl."Id", mci."StockLotId", mci."RawMaterialId") AS RawMaterialStockLotId,
            COALESCE(rm."Name", p."Name", '{DEFAULT_MATERIAL_NAME}') AS RawMaterialName,
            COALESCE(rm_sl."BatchNumber", '{DEFAULT_BATCH_NUMBER}') AS BatchNumber,
            mci."Quantity" AS QuantityUsed,
            COALESCE(uom."Code", puom."Code", '') AS UnitOfMeasure,
            sup."Id" AS SupplierId,
            COALESCE(sup."Name", '{NOT_AVAILABLE}') AS SupplierName
        FROM {DbSchemas.MEAT_PROCESSING}.{DbTables.MEAT_CONSUMED_INGREDIENTS} mci
        LEFT JOIN {DbSchemas.INVENTORY}.{DbTables.STOCK_LOTS} rm_sl ON rm_sl."Id" = mci."StockLotId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.RAW_MATERIALS} rm ON rm."Id" = mci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} uom ON uom."Id" = rm."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.PRODUCTS} p ON p."Id" = mci."RawMaterialId"
        LEFT JOIN {DbSchemas.CATALOG}.{DbTables.UNITS_OF_MEASURE} puom ON puom."Id" = p."UnitOfMeasureId"
        LEFT JOIN {DbSchemas.PURCHASING}.{DbTables.SUPPLIERS} sup ON sup."Id" = rm_sl."SupplierId"
        WHERE mci."MeatBatchId" = @BatchId AND mci."TenantId" = @TenantId;
        """;
}