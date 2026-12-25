using HRManager.Application.Common;

namespace HRManager.Application.JobRequests;

internal static class JobRequestValidation
{
    public static void AddDetailsErrors(
        List<ResultError> errors,
        string? title,
        string? description,
        string? justification)
    {
        if (string.IsNullOrWhiteSpace(title))
            errors.Add(new ResultError(ResultErrorType.Validation, "Job request title is required."));

        if (string.IsNullOrWhiteSpace(description))
            errors.Add(new ResultError(ResultErrorType.Validation, "Job request description is required."));

        if (string.IsNullOrWhiteSpace(justification))
            errors.Add(new ResultError(ResultErrorType.Validation, "Job request justification is required."));
    }

    public static void AddIdError(List<ResultError> errors, Guid id)
    {
        if (id == Guid.Empty)
            errors.Add(new ResultError(ResultErrorType.Validation, "Job request identifier is required."));
    }
}
