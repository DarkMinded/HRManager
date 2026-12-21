using HRManager.Application.Common;

namespace HRManager.Application.Positions;

internal static class PositionValidation
{
    public static void AddDetailsErrors(List<ResultError> errors, string? name, string? description, int hierarchicalLevel)
    {
        if (string.IsNullOrWhiteSpace(name))
            errors.Add(new ResultError(ResultErrorType.Validation, "Position name is required."));

        if (string.IsNullOrWhiteSpace(description))
            errors.Add(new ResultError(ResultErrorType.Validation, "Position description is required."));

        if (hierarchicalLevel < 0)
            errors.Add(new ResultError(ResultErrorType.Validation, "Hierarchical level cannot be negative."));
    }

    public static void AddIdError(List<ResultError> errors, Guid id)
    {
        if (id == Guid.Empty)
            errors.Add(new ResultError(ResultErrorType.Validation, "Position identifier is required."));
    }
}
