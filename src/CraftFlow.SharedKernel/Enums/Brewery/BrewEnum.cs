namespace CraftFlow.SharedKernel.Enums.Brewery;
public enum BrewStage
{
    BREWING_AND_PRIMARY = 1,
    IN_AGING = 2,
    COMPLETED = 3,
    DISCARDED = 4
}

public enum BrewAgingState
{
    IN_CHAMBER = 1,
    READY_FOR_RELEASE = 2,
    RELEASED = 3,
    DISCARDED = 4
}

public enum BrewAgingItemState
{
    IN_CHAMBER = 1,
    RELEASED = 2,
    DISCARDED = 3
}

public enum BrewAgingTrigger
{
    MARK_READY_FOR_RELEASE = 1,
    RELEASE = 2,
    DISCARD = 3
}