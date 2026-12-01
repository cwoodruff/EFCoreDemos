using System.Diagnostics;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using NorthPole.Data;
using NorthPole.Data.Entities;

namespace NorthPole.Workshop.Acts;

/// <summary>
/// Christmas Eve scale: what EF emitted, what the optimizer saw, and what it cost.
/// EF Core 10's VectorDistance is an exact search, so every row gets compared.
/// </summary>
public static class Act5ChristmasEve
{
    private const string Tag = "act5:nearest-warehouse-items";

    public static async Task RunAsync(NorthPoleContext db)
    {
        Ui.Act(5, "Christmas Eve scale (exact search reads every row)");

        var rows = await db.WarehouseItems.CountAsync();
        if (rows == 0)
        {
            Ui.Say("The warehouse is empty. Fill it first:");
            Ui.Row("dotnet run --project src/NorthPole.Workshop -- scale 50000");
            return;
        }

        var timmy = await db.Letters
            .Where(l => l.Child.Name == "Timmy Novak")
            .Select(l => l.Embedding)
            .SingleAsync();

        Ui.Scene($"Timmy's letter against {rows:N0} warehouse items:");

        var timings = new List<double>();
        for (var run = 0; run < 5; run++)
        {
            using var echo = run == 0 ? SqlEcho.On() : null;

            var clock = Stopwatch.StartNew();
            await db.WarehouseItems
                .TagWith(Tag)
                .OrderBy(i => EF.Functions.VectorDistance("cosine", i.Embedding, timmy))
                .Take(5)
                .Select(i => i.Sku)
                .ToListAsync();
            timings.Add(clock.Elapsed.TotalMilliseconds);
        }

        timings.Sort();
        Ui.Row($"Median of 5 runs: {timings[2]:0} ms");

        await PrintPlanAsync(db);
    }

    /// <summary>Fills the warehouse with random unit vectors. Meaningless as toys, fine as a workload.</summary>
    public static async Task ScaleAsync(NorthPoleContext db, int count)
    {
        Ui.Say($"Stocking the warehouse with {count:N0} items...");

        await db.WarehouseItems.ExecuteDeleteAsync();
        db.ChangeTracker.AutoDetectChangesEnabled = false;

        var random = new Random(1225);
        const int batchSize = 2_000;

        for (var done = 0; done < count; done += batchSize)
        {
            var take = Math.Min(batchSize, count - done);
            db.WarehouseItems.AddRange(Enumerable.Range(done, take).Select(n => new WarehouseItem
            {
                Sku = $"NP-{n:D7}",
                Embedding = new SqlVector<float>(RandomUnitVector(random))
            }));

            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            Console.Write($"\r  {done + take:N0} / {count:N0}");
        }

        Console.WriteLine();
        Ui.Say("Done. Now run: dotnet run --project src/NorthPole.Workshop -- act 5");
    }

    private static float[] RandomUnitVector(Random random)
    {
        var vector = new float[NorthPoleContext.EmbeddingDimensions];
        double sumOfSquares = 0;
        for (var i = 0; i < vector.Length; i++)
        {
            // Box-Muller: a normally distributed value per dimension gives an evenly spread direction.
            var u1 = 1.0 - random.NextDouble();
            var u2 = random.NextDouble();
            var value = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
            vector[i] = (float)value;
            sumOfSquares += value * value;
        }

        var length = (float)Math.Sqrt(sumOfSquares);
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= length;
        }

        return vector;
    }

    /// <summary>
    /// Pulls the cached plan for the tagged query and prints its operators, top down.
    /// Needs VIEW SERVER STATE, which sa in a dev container has.
    /// </summary>
    private static async Task PrintPlanAsync(NorthPoleContext db)
    {
        const string sql = """
            SELECT TOP (1) qs.last_logical_reads, qs.last_rows, CAST(qp.query_plan AS nvarchar(max))
            FROM sys.dm_exec_query_stats AS qs
            CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
            CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) AS qp
            WHERE st.text LIKE N'%-- act5:nearest-warehouse-items%'
              AND st.text NOT LIKE N'%dm_exec_query_stats%'
            ORDER BY qs.last_execution_time DESC;
            """;

        try
        {
            await using var connection = new SqlConnection(db.Database.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync() || reader.IsDBNull(2))
            {
                Ui.Say("No cached plan found for the tagged query.");
                return;
            }

            Ui.Scene("What the optimizer did with it:");
            Ui.Row($"Logical reads, last run: {reader.GetInt64(0):N0}");

            XNamespace ns = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";
            var plan = XDocument.Parse(reader.GetString(2));
            foreach (var op in plan.Descendants(ns + "RelOp"))
            {
                var depth = op.Ancestors(ns + "RelOp").Count();
                var name = (string?)op.Attribute("PhysicalOp");
                var logical = (string?)op.Attribute("LogicalOp");
                var estimate = (double?)op.Attribute("EstimateRows") ?? 0;
                var label = logical is not null && logical != name ? $"{name} ({logical})" : name;
                Ui.Row($"{new string(' ', depth * 2)}{label}, estimated rows {estimate:N0}");
            }
        }
        catch (SqlException ex)
        {
            Ui.Say($"Couldn't read the plan cache ({ex.Message}). The query itself ran fine.");
        }
    }
}
