using HRManager.Application.Common;

namespace HRManager.Application.Recruitment;

internal static class RecruitmentValidation
{
    public static void AddCandidateErrors(
        List<ResultError> errors,
        string? candidateName,
        string? email,
        string? phone)
    {
        if (string.IsNullOrWhiteSpace(candidateName))
            errors.Add(new ResultError(ResultErrorType.Validation, "Candidate name is required."));

        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add(new ResultError(ResultErrorType.Validation, "Candidate email is required."));
        }
        else
        {
            var trimmed = email.Trim();
            var atIndex = trimmed.IndexOf('@', StringComparison.Ordinal);
            if (atIndex <= 0 || atIndex == trimmed.Length - 1 || trimmed.Contains(' ', StringComparison.Ordinal))
                errors.Add(new ResultError(ResultErrorType.Validation, "Candidate email is invalid."));
        }

        if (!string.IsNullOrWhiteSpace(phone) && phone.Trim().Length > 50)
            errors.Add(new ResultError(ResultErrorType.Validation, "Candidate phone must be at most 50 characters."));
    }
}
