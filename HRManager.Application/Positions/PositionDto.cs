using HRManager.Application.Common;

namespace HRManager.Application.Positions;

public sealed record PositionDto(Guid Id, string Name, string Description, int HierarchicalLevel);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

internal static class PositionMappings
{
    public static PositionDto ToDto(this Domain.Entities.Position position) =>
        new(position.Id, position.Name, position.Description, position.HierarchicalLevel);
}
