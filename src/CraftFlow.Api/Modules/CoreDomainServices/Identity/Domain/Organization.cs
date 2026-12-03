using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Identity;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Domain;

public sealed class Organization : AggregateRoot
{
    private readonly List<OrganizationMember> _members = new();

    public string Name { get; private set; } = null!;
    public OrganizationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? DeactivatedAtUtc { get; private set; }
    public DateTime? LastRetentionNoticeSentAtUtc { get; private set; }
    public string? SalesDiscountPolicyJson { get; private set; }

    public IReadOnlyCollection<OrganizationMember> Members => _members.AsReadOnly();

    private Organization() { }

    public static Organization Create(string name)
    {
        return new Organization
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Status = OrganizationStatus.ACTIVE,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public OrganizationMember AddMember(Guid userId, TenantRole role)
    {
        var existing = _members.FirstOrDefault(m => m.UserId == userId);
        if (existing != null)
        {
            existing.Activate();
            existing.ChangeRole(role);
            return existing;
        }

        var member = OrganizationMember.Create(Id, userId, role);
        _members.Add(member);
        return member;
    }

    public void RecordRetentionNoticeSent()
    {
        LastRetentionNoticeSentAtUtc = DateTime.UtcNow;
    }

    public void DeactivateByOwner()
    {
        Status = OrganizationStatus.DEACTIVATED_BY_OWNER;
        DeactivatedAtUtc = DateTime.UtcNow;

        foreach (var member in _members)
        {
            member.Deactivate();
        }
    }

    public void Activate()
    {
        Status = OrganizationStatus.ACTIVE;
        DeactivatedAtUtc = null;
        LastRetentionNoticeSentAtUtc = null;
    }

    public void Deactivate()
    {
        Status = OrganizationStatus.SUSPENDED;
    }

    public SalesDiscountPolicy GetDiscountPolicy()
    {
        if (string.IsNullOrWhiteSpace(SalesDiscountPolicyJson))
            return SalesDiscountPolicy.Default();

        return System.Text.Json.JsonSerializer.Deserialize<SalesDiscountPolicy>(SalesDiscountPolicyJson)
            ?? SalesDiscountPolicy.Default();
    }

    public void UpdateDiscountPolicy(SalesDiscountPolicy policy)
    {
        if (policy.MaxTotalDiscountPercentage < 0m || policy.MaxTotalDiscountPercentage > 100m)
            throw new ArgumentOutOfRangeException(nameof(policy), ErrorCodes.General.VALIDATION_ERROR);

        foreach (var tier in policy.CumulativeTiers)
        {
            if (tier.MinTotalSpent <= 0m || tier.DiscountPercentage < 0m || tier.DiscountPercentage > 100m)
                throw new ArgumentException(ErrorCodes.General.VALIDATION_ERROR);
        }

        SalesDiscountPolicyJson = System.Text.Json.JsonSerializer.Serialize(policy);
    }
}