using HRManager.Application.Common;

namespace HRManager.Application.Auth;

internal static class AuthValidation
{
    public static void AddEmailError(List<ResultError> errors, string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add(new ResultError(ResultErrorType.Validation, "Email is required."));
            return;
        }

        var trimmed = email.Trim();
        var atIndex = trimmed.IndexOf('@', StringComparison.Ordinal);
        if (atIndex <= 0 || atIndex == trimmed.Length - 1 || trimmed.Contains(' ', StringComparison.Ordinal))
            errors.Add(new ResultError(ResultErrorType.Validation, "Email address is invalid."));
    }

    public static void AddPasswordErrors(
        List<ResultError> errors,
        string? password,
        string? confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add(new ResultError(ResultErrorType.Validation, "Password is required."));
        }
        else if (password.Length < 8)
        {
            errors.Add(new ResultError(ResultErrorType.Validation, "Password must be at least 8 characters."));
        }

        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
            errors.Add(new ResultError(ResultErrorType.Validation, "Passwords do not match."));
    }

    public static void AddConsentErrors(
        List<ResultError> errors,
        bool privacyNoticeAccepted,
        string? privacyNoticeVersion)
    {
        if (!privacyNoticeAccepted)
        {
            errors.Add(new ResultError(ResultErrorType.Validation, "Privacy notice consent is required."));
            return;
        }

        if (!string.Equals(
                privacyNoticeVersion,
                PrivacyNoticeCatalog.CurrentVersion,
                StringComparison.Ordinal))
        {
            errors.Add(new ResultError(
                ResultErrorType.Validation,
                $"Privacy notice version must be '{PrivacyNoticeCatalog.CurrentVersion}'."));
        }
    }

    public static void AddDisplayNameError(List<ResultError> errors, string? displayName)
    {
        if (displayName is not null && displayName.Trim().Length > 100)
            errors.Add(new ResultError(ResultErrorType.Validation, "Display name must be at most 100 characters."));
    }
}
