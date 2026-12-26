using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace QuickBite.IntegrationTests;

/// <summary>Counts the SQL statements sent to the database, to prove a page does not send one per row.</summary>
public sealed class SqlCounter : DbCommandInterceptor
{
    private int _count;

    public int Count => _count;

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _count);
        return base.ReaderExecutingAsync(command, eventData, result, ct);
    }
}
