namespace CraftFlow.SharedKernel.Enums.Sanitation;

[Flags]
public enum FacilitySanitationZone
{
    NONE = 0,
    FLOOR = 1 << 0,
    WALLS = 1 << 1,
    DRAINS = 1 << 2,
    RACKS = 1 << 3,
    ALL = FLOOR | WALLS | DRAINS | RACKS
}