using CraftFlow.SharedKernel.Enums.Analytics;

namespace CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;

public record DashboardAttentionItemDto(
    DashboardAttentionCategory Category,
    string CategoryKey,
    string Title,
    DateTime DueDate,
    bool IsOverdue,
    Guid? EntityId = null
);