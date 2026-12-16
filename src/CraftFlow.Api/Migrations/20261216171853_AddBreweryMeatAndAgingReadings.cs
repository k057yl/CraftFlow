using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBreweryMeatAndAgingReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "brewery");

            migrationBuilder.EnsureSchema(
                name: "meat_processing");

            migrationBuilder.CreateTable(
                name: "aging_readings",
                schema: "cheese_making",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AgingLotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Temperature = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    HumidityPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    SampleWeightKg = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Flipped = table.Column<bool>(type: "boolean", nullable: false),
                    WashedOrBrushed = table.Column<bool>(type: "boolean", nullable: false),
                    SensoryNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_aging_readings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_aging_readings_aging_lots_AgingLotId",
                        column: x => x.AgingLotId,
                        principalSchema: "cheese_making",
                        principalTable: "aging_lots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "brew_batches",
                schema: "brewery",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    DestinationWarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentLocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResponsibleUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    BatchNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RecipeName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PlannedVolumeLiters = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OriginalGravityPlato = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    CurrentGravityPlato = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    CurrentPh = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    TargetTemperature = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    FermenterInfo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ActualOutputQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitsCount = table.Column<int>(type: "integer", nullable: false),
                    OverheadPercentage = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    DiscardReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Stage = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    NotificationStage = table.Column<int>(type: "integer", nullable: false),
                    TargetDurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MovedToConditioningAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DiscardedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brew_batches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "meat_batches",
                schema: "meat_processing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    DestinationWarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentLocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResponsibleUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    BatchNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RecipeName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RawMeatWeightKg = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SaltPercentage = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    NitriteSaltPercentage = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    CurrentWeightKg = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    TargetTemperature = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    TargetHumidityPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    ChamberOrHookInfo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ActualOutputQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitsCount = table.Column<int>(type: "integer", nullable: false),
                    OverheadPercentage = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    DiscardReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Stage = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    NotificationStage = table.Column<int>(type: "integer", nullable: false),
                    TargetDurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StageChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DiscardedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meat_batches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brew_consumed_ingredients",
                schema: "brewery",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    BrewBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockLotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RawMaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brew_consumed_ingredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_brew_consumed_ingredients_brew_batches_BrewBatchId",
                        column: x => x.BrewBatchId,
                        principalSchema: "brewery",
                        principalTable: "brew_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "brew_readings",
                schema: "brewery",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BrewBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GravityPlato = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    Ph = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    Temperature = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    PressureBar = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    DryHoppedOrTransferred = table.Column<bool>(type: "boolean", nullable: false),
                    SensoryNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brew_readings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_brew_readings_brew_batches_BrewBatchId",
                        column: x => x.BrewBatchId,
                        principalSchema: "brewery",
                        principalTable: "brew_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "meat_consumed_ingredients",
                schema: "meat_processing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    MeatBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockLotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RawMaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meat_consumed_ingredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_meat_consumed_ingredients_meat_batches_MeatBatchId",
                        column: x => x.MeatBatchId,
                        principalSchema: "meat_processing",
                        principalTable: "meat_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "meat_readings",
                schema: "meat_processing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MeatBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CurrentWeightKg = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Temperature = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    HumidityPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    TurnedOrSmoked = table.Column<bool>(type: "boolean", nullable: false),
                    SensoryNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meat_readings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_meat_readings_meat_batches_MeatBatchId",
                        column: x => x.MeatBatchId,
                        principalSchema: "meat_processing",
                        principalTable: "meat_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AGING_READINGS_LOT_RECORDED_AT",
                schema: "cheese_making",
                table: "aging_readings",
                columns: new[] { "AgingLotId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BREW_BATCHES_TENANT_STAGE",
                schema: "brewery",
                table: "brew_batches",
                columns: new[] { "TenantId", "Stage" });

            migrationBuilder.CreateIndex(
                name: "IX_BREW_CONSUMED_INGREDIENTS_BATCH",
                schema: "brewery",
                table: "brew_consumed_ingredients",
                column: "BrewBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_BREW_CONSUMED_INGREDIENTS_TENANT",
                schema: "brewery",
                table: "brew_consumed_ingredients",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BREW_READINGS_BATCH_RECORDED_AT",
                schema: "brewery",
                table: "brew_readings",
                columns: new[] { "BrewBatchId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MEAT_BATCHES_TENANT_STAGE",
                schema: "meat_processing",
                table: "meat_batches",
                columns: new[] { "TenantId", "Stage" });

            migrationBuilder.CreateIndex(
                name: "IX_MEAT_CONSUMED_INGREDIENTS_BATCH",
                schema: "meat_processing",
                table: "meat_consumed_ingredients",
                column: "MeatBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_MEAT_CONSUMED_INGREDIENTS_TENANT",
                schema: "meat_processing",
                table: "meat_consumed_ingredients",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MEAT_READINGS_BATCH_RECORDED_AT",
                schema: "meat_processing",
                table: "meat_readings",
                columns: new[] { "MeatBatchId", "RecordedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "aging_readings",
                schema: "cheese_making");

            migrationBuilder.DropTable(
                name: "brew_consumed_ingredients",
                schema: "brewery");

            migrationBuilder.DropTable(
                name: "brew_readings",
                schema: "brewery");

            migrationBuilder.DropTable(
                name: "meat_consumed_ingredients",
                schema: "meat_processing");

            migrationBuilder.DropTable(
                name: "meat_readings",
                schema: "meat_processing");

            migrationBuilder.DropTable(
                name: "brew_batches",
                schema: "brewery");

            migrationBuilder.DropTable(
                name: "meat_batches",
                schema: "meat_processing");
        }
    }
}
