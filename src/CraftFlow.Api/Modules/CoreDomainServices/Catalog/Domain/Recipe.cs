using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Domain;

public sealed class Recipe : AggregateRoot, ITenantEntity
{
    private readonly List<RecipeIngredient> _ingredients = [];

    public Guid TenantId { get; private set; }
    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public AppModule TargetModule { get; private set; }
    public decimal TargetOutputQuantity { get; private set; }
    public bool IsAgingRequired { get; private set; }
    public int? DefaultMinAgingDays { get; private set; }
    public int TargetDurationMinutes { get; private set; }
    public int ReminderMinutesBeforeEnd { get; private set; }
    public int? DefaultShelfLifeDays { get; private set; }
    public decimal? DefaultOverheadPercentage { get; private set; }
    public string? TechnologyNotes { get; private set; }

    public IReadOnlyCollection<RecipeIngredient> Ingredients => _ingredients.AsReadOnly();

    private Recipe() { }

    public static Recipe Create(
        Guid productId,
        string name,
        decimal targetOutputQuantity,
        AppModule targetModule = AppModule.CHEESE_MAKING,
        bool isAgingRequired = false,
        int? defaultMinAgingDays = null,
        int targetDurationMinutes = 180,
        int reminderMinutesBeforeEnd = 15,
        int? defaultShelfLifeDays = null,
        decimal? defaultOverheadPercentage = null,
        string? technologyNotes = null)
    {
        if (targetOutputQuantity <= 0)
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_TARGET_OUTPUT);

        if (isAgingRequired && (defaultMinAgingDays is null or <= 0))
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_AGING_DAYS);

        if (defaultShelfLifeDays is <= 0 || defaultOverheadPercentage is < 0)
            throw new ArgumentException(ErrorCodes.General.VALIDATION_ERROR);

        var normalizedDuration = targetDurationMinutes > 0 ? targetDurationMinutes : 180;
        var normalizedReminder = NormalizeReminderMinutes(reminderMinutesBeforeEnd, normalizedDuration);

        return new Recipe
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Name = name.Trim(),
            TargetModule = targetModule,
            TargetOutputQuantity = targetOutputQuantity,
            IsAgingRequired = isAgingRequired,
            DefaultMinAgingDays = isAgingRequired ? defaultMinAgingDays : null,
            TargetDurationMinutes = normalizedDuration,
            ReminderMinutesBeforeEnd = normalizedReminder,
            DefaultShelfLifeDays = defaultShelfLifeDays,
            DefaultOverheadPercentage = defaultOverheadPercentage,
            TechnologyNotes = string.IsNullOrWhiteSpace(technologyNotes) ? null : technologyNotes.Trim()
        };
    }

    public void Update(
        string name,
        decimal targetOutputQuantity,
        bool isAgingRequired,
        int? defaultMinAgingDays,
        int targetDurationMinutes,
        int reminderMinutesBeforeEnd = 15,
        int? defaultShelfLifeDays = null,
        decimal? defaultOverheadPercentage = null,
        string? technologyNotes = null)
    {
        if (string.IsNullOrWhiteSpace(name) || targetOutputQuantity <= 0)
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_TARGET_OUTPUT);

        if (isAgingRequired && (defaultMinAgingDays is null or <= 0))
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_AGING_DAYS);

        if (defaultShelfLifeDays is <= 0 || defaultOverheadPercentage is < 0)
            throw new ArgumentException(ErrorCodes.General.VALIDATION_ERROR);

        var normalizedDuration = targetDurationMinutes > 0 ? targetDurationMinutes : 180;

        Name = name.Trim();
        TargetOutputQuantity = targetOutputQuantity;
        IsAgingRequired = isAgingRequired;
        DefaultMinAgingDays = isAgingRequired ? defaultMinAgingDays : null;
        TargetDurationMinutes = normalizedDuration;
        ReminderMinutesBeforeEnd = NormalizeReminderMinutes(reminderMinutesBeforeEnd, normalizedDuration);
        DefaultShelfLifeDays = defaultShelfLifeDays;
        DefaultOverheadPercentage = defaultOverheadPercentage;
        TechnologyNotes = string.IsNullOrWhiteSpace(technologyNotes) ? null : technologyNotes.Trim();
    }

    public void UpdateTargetDuration(int durationMinutes)
    {
        if (durationMinutes <= 0)
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_TARGET_OUTPUT);

        TargetDurationMinutes = durationMinutes;
        ReminderMinutesBeforeEnd = NormalizeReminderMinutes(ReminderMinutesBeforeEnd, durationMinutes);
    }

    public void AddIngredient(Guid rawMaterialId, decimal quantity)
    {
        if (rawMaterialId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.General.VALIDATION_ERROR);

        if (quantity <= 0)
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_INGREDIENT_QUANTITY);

        var existing = _ingredients.FirstOrDefault(i => i.RawMaterialId == rawMaterialId);
        if (existing != null)
        {
            existing.UpdateQuantity(existing.Quantity + quantity);
            return;
        }

        _ingredients.Add(new RecipeIngredient(Id, rawMaterialId, null, quantity));
    }

    public void AddProductIngredient(Guid productId, decimal quantity)
    {
        if (productId == Guid.Empty || productId == ProductId)
            throw new ArgumentException(ErrorCodes.General.VALIDATION_ERROR);

        if (quantity <= 0)
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_INGREDIENT_QUANTITY);

        var existing = _ingredients.FirstOrDefault(i => i.ProductId == productId);
        if (existing != null)
        {
            existing.UpdateQuantity(existing.Quantity + quantity);
            return;
        }

        _ingredients.Add(new RecipeIngredient(Id, null, productId, quantity));
    }

    public void RemoveIngredient(Guid rawMaterialId)
    {
        _ingredients.RemoveAll(i => i.RawMaterialId == rawMaterialId);
    }

    private static int NormalizeReminderMinutes(int reminderMinutes, int totalDurationMinutes)
    {
        if (reminderMinutes <= 0) return 0;
        return reminderMinutes >= totalDurationMinutes ? 0 : reminderMinutes;
    }
}