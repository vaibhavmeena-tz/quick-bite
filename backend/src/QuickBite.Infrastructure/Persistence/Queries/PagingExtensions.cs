using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;

namespace QuickBite.Infrastructure.Persistence.Queries;

internal static class PagingExtensions
{
    /// <summary>
    /// The only paging code in the project; every list uses it. The database counts and cuts,
    /// so only one page of rows ever travels. The query must already be sorted, ending in a
    /// unique column, otherwise a row could show up on two pages or on none.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, PageQuery page, CancellationToken ct)
    {
        var totalItems = await query.CountAsync(ct);
        var items = await query
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(ct);

        return new PagedResult<T>(items, page.Page, page.PageSize, totalItems);
    }
}
