using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NorthPole.Workshop;

/// <summary>
/// Prints the SQL that was actually sent to the server, as it was sent.
/// Not ToQueryString(): this is the real command text.
/// </summary>
public sealed class SqlEcho : DbCommandInterceptor
{
    public static SqlEcho Instance { get; } = new();

    private static readonly AsyncLocal<bool> Enabled = new();

    /// <summary>Echo every command run inside the returned scope.</summary>
    public static IDisposable On()
    {
        Enabled.Value = true;
        return new Scope();
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Print(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Print(command);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    private static void Print(DbCommand command)
    {
        if (!Enabled.Value)
        {
            return;
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine();
        foreach (var line in command.CommandText.Split('\n'))
        {
            Console.WriteLine($"    {line.TrimEnd()}");
        }

        Console.ResetColor();
        Console.WriteLine();
    }

    private sealed class Scope : IDisposable
    {
        public void Dispose() => Enabled.Value = false;
    }
}
