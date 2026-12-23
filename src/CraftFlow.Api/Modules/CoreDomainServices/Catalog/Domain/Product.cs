using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Domain
{
    public sealed class Product : Entity, ITenantEntity
    {
        public Guid TenantId { get; private set; }
        public string Name { get; private set; } = null!;
        public Guid UnitOfMeasureId { get; private set; }
        public UnitOfMeasure UnitOfMeasure { get; private set; } = null!;
        public decimal DiscountPercentage { get; private set; }
        public bool IsSemiFinished { get; private set; }

        private Product() { }

        public static Product Create(string name, Guid unitOfMeasureId, bool isSemiFinished = false)
        {
            return new Product
            {
                Id = Guid.NewGuid(),
                Name = name,
                UnitOfMeasureId = unitOfMeasureId,
                IsSemiFinished = isSemiFinished
            };
        }

        public void Rename(string name) => Name = name;

        public void SetSemiFinished(bool isSemiFinished) => IsSemiFinished = isSemiFinished;

        public void SetDiscount(decimal discountPercentage)
        {
            if (discountPercentage < 0m || discountPercentage > 100m)
                throw new ArgumentOutOfRangeException(nameof(discountPercentage), ErrorCodes.General.VALIDATION_ERROR);

            DiscountPercentage = discountPercentage;
        }
    }
}