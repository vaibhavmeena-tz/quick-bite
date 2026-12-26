using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Common;

/// <summary>The paging part of every list request. No list can be asked for without a limit.</summary>
public abstract record PageQuery
{
    public const int MaxPageSize = 100;

    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = 20;
}

/// <summary>One page of any list, with the totals a caller needs to show "page 2 of 7".</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems)
{
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
}

/// <summary>The words a caller may use for the sort direction. Anything else is a 400.</summary>
public static class SortDirections
{
    public const string Asc = "asc";
    public const string Desc = "desc";
    public const string Error = "SortDirection must be 'asc' or 'desc'.";
}
