namespace CraftFlow.SharedKernel.Enums.Inventory;

public enum BatchNotificationStage
{
    NONE = 0,
    STARTED_SENT = 1,
    PRE_24H_SENT = 2,
    PRE_FINAL_SENT = 3,
    COMPLETED_SENT = 4,
    OVERDUE_REMINDER_SENT = 5,
    OVERDUE_ESCALATED = 6
}