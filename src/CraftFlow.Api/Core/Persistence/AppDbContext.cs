using CraftFlow.Api.Core.Domain;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Linq.Expressions;
using System.Text.Json;

namespace CraftFlow.Api.Core.Persistence;

public class AppDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;
    private const string DEFAULT_SCHEMA = "public";

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
        _tenantContext = new DesignTimeTenantContext();
    }

    #region Accounts, SaaS & Audit

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();
    public DbSet<User> Users => Set<User>();
    public DbSet<SystemAdmin> SystemAdmins => Set<SystemAdmin>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<SubscriptionInvoice> SubscriptionInvoices => Set<SubscriptionInvoice>();

    #endregion

    #region Catalog, Inventory, Purchasing & Sales

    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<RawMaterial> RawMaterials => Set<RawMaterial>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StorageLocation> StorageLocations => Set<StorageLocation>();
    public DbSet<StockLot> StockLots => Set<StockLot>();
    public DbSet<StockLotItem> StockLotItems => Set<StockLotItem>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesPromo> SalesPromos => Set<SalesPromo>();

    #endregion

    #region Sanitation

    public DbSet<SanitationRule> SanitationRules => Set<SanitationRule>();
    public DbSet<SanitationTask> SanitationTasks => Set<SanitationTask>();
    public DbSet<SanitationLog> SanitationLogs => Set<SanitationLog>();

    #endregion

    #region Production Verticals

    // CheeseMaking & Aging
    public DbSet<CheeseBatch> CheeseBatches => Set<CheeseBatch>();
    public DbSet<CheeseReading> CheeseReadings => Set<CheeseReading>();
    public DbSet<CheeseConsumedIngredient> CheeseConsumedIngredients => Set<CheeseConsumedIngredient>();
    public DbSet<CheeseAgingChamber> CheeseAgingChambers => Set<CheeseAgingChamber>();
    public DbSet<CheeseAgingLot> CheeseAgingLots => Set<CheeseAgingLot>();
    public DbSet<CheeseAgingLotItem> CheeseAgingLotItems => Set<CheeseAgingLotItem>();
    public DbSet<CheeseAgingReading> CheeseAgingReadings => Set<CheeseAgingReading>();

    // Fermentation
    public DbSet<FermentationBatch> FermentationBatches => Set<FermentationBatch>();
    public DbSet<FermentationReading> FermentationReadings => Set<FermentationReading>();
    public DbSet<FermentationConsumedIngredient> FermentationConsumedIngredients => Set<FermentationConsumedIngredient>();

    // Brewery
    public DbSet<BrewBatch> BrewBatches => Set<BrewBatch>();
    public DbSet<BrewReading> BrewReadings => Set<BrewReading>();
    public DbSet<BrewConsumedIngredient> BrewConsumedIngredients => Set<BrewConsumedIngredient>();
    public DbSet<BrewAgingChamber> BrewAgingChambers => Set<BrewAgingChamber>();
    public DbSet<BrewAgingLot> BrewAgingLots => Set<BrewAgingLot>();
    public DbSet<BrewAgingLotItem> BrewAgingLotItems => Set<BrewAgingLotItem>();
    public DbSet<BrewAgingReading> BrewAgingReadings => Set<BrewAgingReading>();

    // MeatProcessing
    public DbSet<MeatBatch> MeatBatches => Set<MeatBatch>();
    public DbSet<MeatReading> MeatReadings => Set<MeatReading>();
    public DbSet<MeatConsumedIngredient> MeatConsumedIngredients => Set<MeatConsumedIngredient>();
    public DbSet<MeatAgingChamber> MeatAgingChambers => Set<MeatAgingChamber>();
    public DbSet<MeatAgingLot> MeatAgingLots => Set<MeatAgingLot>();
    public DbSet<MeatAgingLotItem> MeatAgingLotItems => Set<MeatAgingLotItem>();
    public DbSet<MeatAgingReading> MeatAgingReadings => Set<MeatAgingReading>();

    #endregion

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(DEFAULT_SCHEMA);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        ConfigureTenantGlobalFilters(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ProcessTenantEntities();

        var auditEntries = PrepareAuditEntries();

        var result = await base.SaveChangesAsync(cancellationToken);

        if (auditEntries.Count > 0)
        {
            await SaveAuditLogsAsync(auditEntries, cancellationToken);
        }

        return result;
    }

    #region Tenant & Filter Logic

    private void ConfigureTenantGlobalFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>().HasQueryFilter(e =>
            _tenantContext.Role == TenantRole.SUPER_ADMIN || e.TenantId == _tenantContext.TenantId);

        var contextInstance = Expression.Constant(this);
        var tenantContextField = Expression.Field(contextInstance, nameof(_tenantContext));

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.IsOwned() || entityType.ClrType == typeof(AuditLog))
            {
                continue;
            }

            var clrType = entityType.ClrType;
            if (typeof(ITenantEntity).IsAssignableFrom(clrType))
            {
                var parameter = Expression.Parameter(clrType, "e");

                var roleProperty = Expression.Property(tenantContextField, nameof(ITenantContext.Role));
                var isSuperAdmin = Expression.Equal(roleProperty, Expression.Constant(TenantRole.SUPER_ADMIN));

                var tenantIdProperty = Expression.Property(parameter, nameof(ITenantEntity.TenantId));
                var contextTenantId = Expression.Property(tenantContextField, nameof(ITenantContext.TenantId));
                var isSameTenant = Expression.Equal(tenantIdProperty, contextTenantId);

                var filterBody = Expression.OrElse(isSuperAdmin, isSameTenant);
                var lambda = Expression.Lambda(filterBody, parameter);

                modelBuilder.Entity(clrType).HasQueryFilter(lambda);
            }
        }
    }

    private void ProcessTenantEntities()
    {
        var currentTenantId = _tenantContext.TenantId;
        var isSuperAdmin = _tenantContext.Role == TenantRole.SUPER_ADMIN;

        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    ValidateAndSetTenantIdOnAdd(entry, currentTenantId, isSuperAdmin);
                    break;

                case EntityState.Modified:
                    ValidateTenantIdOnModify(entry, currentTenantId, isSuperAdmin);
                    break;

                case EntityState.Deleted:
                    ValidateTenantIdOnDelete(entry, currentTenantId, isSuperAdmin);
                    break;
            }
        }
    }

    private static void ValidateAndSetTenantIdOnAdd(EntityEntry<ITenantEntity> entry, Guid currentTenantId, bool isSuperAdmin)
    {
        var entityTenantId = entry.Property(nameof(ITenantEntity.TenantId)).CurrentValue as Guid?;
        var hasExplicitTenantId = entityTenantId.HasValue && entityTenantId.Value != Guid.Empty;

        if (isSuperAdmin)
        {
            if (hasExplicitTenantId) return;
            if (currentTenantId != Guid.Empty)
            {
                entry.Property(nameof(ITenantEntity.TenantId)).CurrentValue = currentTenantId;
                return;
            }
            throw new InvalidOperationException(ErrorCodes.General.INVALID_TENANT);
        }

        if (hasExplicitTenantId)
        {
            if (currentTenantId != Guid.Empty && entityTenantId!.Value != currentTenantId)
            {
                throw new UnauthorizedAccessException(ErrorCodes.Auth.ACCESS_DENIED);
            }
            return;
        }

        if (currentTenantId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(ErrorCodes.General.INVALID_TENANT);
        }

        entry.Property(nameof(ITenantEntity.TenantId)).CurrentValue = currentTenantId;
    }

    private static void ValidateTenantIdOnModify(EntityEntry<ITenantEntity> entry, Guid currentTenantId, bool isSuperAdmin)
    {
        if (entry.Property(nameof(ITenantEntity.TenantId)).IsModified)
        {
            throw new UnauthorizedAccessException(ErrorCodes.Auth.ACCESS_DENIED);
        }

        if (!isSuperAdmin && currentTenantId != Guid.Empty && entry.Entity.TenantId != currentTenantId)
        {
            throw new UnauthorizedAccessException(ErrorCodes.Auth.ACCESS_DENIED);
        }
    }

    private static void ValidateTenantIdOnDelete(EntityEntry<ITenantEntity> entry, Guid currentTenantId, bool isSuperAdmin)
    {
        if (!isSuperAdmin && currentTenantId != Guid.Empty && entry.Entity.TenantId != currentTenantId)
        {
            throw new UnauthorizedAccessException(ErrorCodes.Auth.ACCESS_DENIED);
        }
    }

    #endregion

    #region Audit Logs Logic

    private static readonly HashSet<string> SensitiveProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "PasswordHash",
        "RefreshTokenHash",
        "OtpCode",
        "SecurityStamp"
    };

    private static readonly HashSet<string> IgnoredAuditEntities = new(StringComparer.Ordinal)
    {
        nameof(AuditLog),
        nameof(StockLotItem),
        nameof(CheeseReading),
        nameof(CheeseConsumedIngredient),
        nameof(CheeseAgingLotItem),
        nameof(CheeseAgingReading),
        nameof(FermentationConsumedIngredient),
        nameof(FermentationReading),
        nameof(BrewConsumedIngredient),
        nameof(BrewReading),
        nameof(BrewAgingLotItem),
        nameof(BrewAgingReading),
        nameof(MeatConsumedIngredient),
        nameof(MeatReading),
        nameof(MeatAgingLotItem),
        nameof(MeatAgingReading),
        nameof(PurchaseOrderItem),
        nameof(RecipeIngredient),
        nameof(StorageLocation),
        nameof(SystemAdmin),
        nameof(TenantSubscription),
        nameof(SubscriptionPlan),
        nameof(SubscriptionPayment),
        nameof(SubscriptionInvoice),
    };

    private static readonly string[] ReadableIdentifierProperties =
    [
        "Name",
        "BatchNumber",
        "OrderNumber",
        "Email",
        "Title"
    ];

    private List<(EntityEntry Entry, string EntityName, string Action, string Details, Dictionary<string, object?> Changes)> PrepareAuditEntries()
    {
        var auditEntries = new List<(EntityEntry, string, string, string, Dictionary<string, object?>)>();

        var entriesToAudit = ChangeTracker.Entries()
            .Where(e => !IgnoredAuditEntities.Contains(e.Entity.GetType().Name) &&
                       (e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted))
            .ToList();

        foreach (var entry in entriesToAudit)
        {
            var entityName = entry.Entity.GetType().Name;
            var action = entry.State.ToString();
            var changes = new Dictionary<string, object?>();

            if (entry.State == EntityState.Added)
            {
                foreach (var prop in entry.CurrentValues.Properties)
                {
                    if (SensitiveProperties.Contains(prop.Name)) continue;
                    changes[prop.Name] = entry.CurrentValues[prop];
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                foreach (var prop in entry.Properties.Where(p => p.IsModified))
                {
                    if (SensitiveProperties.Contains(prop.Metadata.Name)) continue;
                    changes[prop.Metadata.Name] = new
                    {
                        Old = prop.OriginalValue,
                        New = prop.CurrentValue
                    };
                }
            }
            else if (entry.State == EntityState.Deleted)
            {
                foreach (var prop in entry.OriginalValues.Properties)
                {
                    if (SensitiveProperties.Contains(prop.Name)) continue;
                    changes[prop.Name] = entry.OriginalValues[prop];
                }
            }

            if (changes.Count == 0) continue;

            var identifier = ExtractReadableIdentifier(entry);
            var details = string.IsNullOrWhiteSpace(identifier)
                ? entityName
                : $"{entityName}: {identifier}";

            auditEntries.Add((entry, entityName, action, details, changes));
        }

        return auditEntries;
    }

    private static string? ExtractReadableIdentifier(EntityEntry entry)
    {
        var values = entry.State == EntityState.Deleted ? entry.OriginalValues : entry.CurrentValues;

        foreach (var propName in ReadableIdentifierProperties)
        {
            var prop = values.Properties.FirstOrDefault(p => p.Name.Equals(propName, StringComparison.OrdinalIgnoreCase));
            if (prop != null)
            {
                var val = values[prop]?.ToString();
                if (!string.IsNullOrWhiteSpace(val))
                {
                    return val;
                }
            }
        }

        return null;
    }

    private async Task SaveAuditLogsAsync(
        List<(EntityEntry Entry, string EntityName, string Action, string Details, Dictionary<string, object?> Changes)> auditEntries,
        CancellationToken cancellationToken)
    {
        var logs = new List<AuditLog>();
        var isSuperAdmin = _tenantContext.Role == TenantRole.SUPER_ADMIN;

        foreach (var item in auditEntries)
        {
            var changesJson = JsonSerializer.Serialize(item.Changes);

            var tenantIdForAudit = isSuperAdmin
                ? Guid.Empty
                : (_tenantContext.TenantId != Guid.Empty
                    ? _tenantContext.TenantId
                    : (item.Entry.Entity is ITenantEntity te ? te.TenantId : Guid.Empty));

            logs.Add(AuditLog.Create(
                tenantIdForAudit,
                _tenantContext.UserId,
                _tenantContext.UserEmail ?? string.Empty,
                item.EntityName,
                item.Action,
                item.Details,
                changesJson
            ));
        }

        AuditLogs.AddRange(logs);
        await base.SaveChangesAsync(cancellationToken);
    }

    #endregion

    private sealed class DesignTimeTenantContext : ITenantContext
    {
        public Guid TenantId => Guid.Empty;
        public Guid UserId => Guid.Empty;
        public string? UserEmail => null;
        public TenantRole Role => TenantRole.SUPER_ADMIN;
        public bool IsResolved => true;
    }
}