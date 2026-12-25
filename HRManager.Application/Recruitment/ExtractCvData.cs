using HRManager.Application.Common;
using HRManager.Application.Security;
using MediatR;

namespace HRManager.Application.Recruitment;

public sealed class ExtractCvDataQuery
    : IRequest<Result<ParsedCvData>>, IRequirePermission, IValidatable
{
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];

    public string PermissionKey => PermissionCatalog.ApplicationsWrite;

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        if (string.IsNullOrWhiteSpace(FileName))
            errors.Add(new ResultError(ResultErrorType.Validation, "CV file name is required."));
        if (Content.Length == 0)
            errors.Add(new ResultError(ResultErrorType.Validation, "CV file is required."));
        return errors;
    }
}

public sealed class ExtractCvDataHandler : IRequestHandler<ExtractCvDataQuery, Result<ParsedCvData>>
{
    private readonly ICvParser _parser;

    public ExtractCvDataHandler(ICvParser parser)
    {
        _parser = parser;
    }

    public Task<Result<ParsedCvData>> Handle(
        ExtractCvDataQuery request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_parser.Parse(request.FileName, request.Content));
    }
}
