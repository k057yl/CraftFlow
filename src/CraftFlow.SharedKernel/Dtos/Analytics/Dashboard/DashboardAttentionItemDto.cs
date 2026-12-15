namespace CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;

public record DashboardAttentionItemDto(
    string CategoryKey,
    string Title,
    DateTime DueDate,
    bool IsOverdue
);