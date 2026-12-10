namespace CraftFlow.SharedKernel.Dtos.Dashboard;

public record DashboardAttentionItemDto(
    string CategoryKey,
    string Title,
    DateTime DueDate,
    bool IsOverdue
);