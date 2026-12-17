using AccessHub.BuildingBlocks.Domain;

namespace AccessHub.BuildingBlocks.Application;

/// <summary>A validated page of a list. Pages start at 1.</summary>
public sealed record PageRequest
{
    /// <summary>Largest page size a client may ask for.</summary>
    public const int MaxPageSize = 100;

    private const int DefaultPageSize = 20;

    // Keeps Skip inside an int.
    private const int MaxPage = int.MaxValue / MaxPageSize;

    private PageRequest(int page, int pageSize) => (Page, PageSize) = (page, pageSize);

    /// <summary>1-based page number.</summary>
    public int Page { get; }

    /// <summary>Items per page.</summary>
    public int PageSize { get; }

    /// <summary>Rows before this page.</summary>
    public int Skip => (Page - 1) * PageSize;

    /// <summary>Validates client input, applying the defaults for missing values.</summary>
    public static Result<PageRequest> Create(int? page, int? pageSize)
    {
        var request = new PageRequest(page ?? 1, pageSize ?? DefaultPageSize);
        var errors = new Dictionary<string, string[]>();
        if (request.Page is < 1 or > MaxPage)
        {
            errors["page"] = [$"page must be between 1 and {MaxPage}."];
        }

        if (request.PageSize is < 1 or > MaxPageSize)
        {
            errors["pageSize"] = [$"pageSize must be between 1 and {MaxPageSize}."];
        }

        return errors.Count == 0 ? request : Error.Validation(errors);
    }
}
