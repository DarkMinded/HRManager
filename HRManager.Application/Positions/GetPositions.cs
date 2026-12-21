using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed class GetPositionsQuery : IRequest<Result<PagedResult<PositionDto>>>, IRequirePermission, IValidatable
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    public string PermissionKey => PermissionCatalog.PositionsRead;

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        if (Page < 1)
            errors.Add(new ResultError(ResultErrorType.Validation, "Page must be at least 1."));

        if (PageSize is < 1 or > 100)
            errors.Add(new ResultError(ResultErrorType.Validation, "Page size must be between 1 and 100."));

        return errors;
    }
}

public sealed class GetPositionsHandler : IRequestHandler<GetPositionsQuery, Result<PagedResult<PositionDto>>>
{
    private readonly IPositionRepository _repository;

    public GetPositionsHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<PagedResult<PositionDto>>> Handle(
        GetPositionsQuery request,
        CancellationToken cancellationToken)
    {
        var positions = await _repository.GetAllAsync(cancellationToken);
        var filtered = string.IsNullOrWhiteSpace(request.Search)
            ? positions
            : positions
                .Where(position =>
                    position.Name.Contains(request.Search.Trim(), StringComparison.OrdinalIgnoreCase)
                    || position.Description.Contains(request.Search.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

        var items = filtered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(position => position.ToDto())
            .ToList();

        return Result.Success(new PagedResult<PositionDto>(items, request.Page, request.PageSize, filtered.Count));
    }
}
