using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NorthPole.Data;
using NorthPole.Data.Seed;
using NorthPole.Workshop;
using NorthPole.Workshop.Acts;

var command = args.Length > 0 ? args[0].ToLowerInvariant() : "all";

try
{
    return command switch
    {
        "all" => await RunActsAsync(1, 2, 3, 4, 5),
        "act" when args.Length > 1 && int.TryParse(args[1], out var act) && act is >= 1 and <= 5 => await RunActsAsync(act),
        "ask" when args.Length > 1 => await AskAsync(args),
        "scale" => await ScaleAsync(args),
        "embed" => await EmbedAsync(),
        "reset" => await ResetAsync(),
        _ => Usage()
    };
}
// Class 20 and up means the connection itself failed. 18456 is a bad login, 4060 a database we can't open.
catch (SqlException ex) when (ex.Class >= 20 || ex.Number is 18456 or 4060)
{
    Console.Error.WriteLine($"""

        Couldn't reach SQL Server: {ex.Message}

        Check the connection string in src/NorthPole.Workshop/appsettings.json, or override it:
          export ConnectionStrings__NorthPole="Server=localhost,1433;Database=NorthPole;User Id=sa;Password=<yours>;TrustServerCertificate=True"
        """);
    return 1;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"""

        Couldn't reach Ollama: {ex.Message}

        The five acts run from cached embeddings and don't need it. 'ask' and 'embed' do:
          ollama pull all-minilm
        """);
    return 1;
}

async Task<NorthPoleContext> OpenWorkshopAsync(IEmbeddingGenerator<string, Embedding<float>> embeddings)
{
    var db = Workshop.CreateContext();
    await db.Database.MigrateAsync();

    if (await Seeder.SeedAsync(db, embeddings))
    {
        Ui.Say($"Stocked the workshop: {SeedData.Toys.Count} toys and {SeedData.Letters.Count} letters.");
    }

    return db;
}

async Task<int> RunActsAsync(params int[] acts)
{
    using var embeddings = Workshop.CreateEmbeddingGenerator();
    await using var db = await OpenWorkshopAsync(embeddings);

    foreach (var act in acts)
    {
        switch (act)
        {
            case 1: await Act1Envelope.RunAsync(db); break;
            case 2: await Act2Letter.RunAsync(db); break;
            case 3: await Act3ChangeOfHeart.RunAsync(db, embeddings); break;
            case 4: await Act4Meaning.RunAsync(db, embeddings); break;
            case 5: await Act5ChristmasEve.RunAsync(db); break;
        }
    }

    Console.WriteLine();
    return 0;
}

async Task<int> AskAsync(string[] arguments)
{
    int? age = null;
    var ageFlag = Array.IndexOf(arguments, "--age");
    if (ageFlag > 0 && ageFlag + 1 < arguments.Length && int.TryParse(arguments[ageFlag + 1], out var parsed))
    {
        age = parsed;
    }

    using var embeddings = Workshop.CreateEmbeddingGenerator();
    await using var db = await OpenWorkshopAsync(embeddings);
    await AskSanta.RunAsync(db, embeddings, arguments[1], age);
    Console.WriteLine();
    return 0;
}

async Task<int> ScaleAsync(string[] arguments)
{
    var count = arguments.Length > 1 && int.TryParse(arguments[1], out var parsed) ? parsed : 50_000;

    using var embeddings = Workshop.CreateEmbeddingGenerator();
    await using var db = await OpenWorkshopAsync(embeddings);
    await Act5ChristmasEve.ScaleAsync(db, count);
    return 0;
}

// Rebuilds src/NorthPole.Data/Seed/embeddings.json from the live model.
// Run this if you change the seed text or switch models.
async Task<int> EmbedAsync()
{
    var seedFolder = FindSeedFolder();
    if (seedFolder is null)
    {
        Console.Error.WriteLine("Run 'embed' from inside the repository so I can find src/NorthPole.Data/Seed.");
        return 1;
    }

    using var ollama = Workshop.CreateOllama();
    IEmbeddingGenerator<string, Embedding<float>> generator = ollama;

    var texts = SeedData.AllEmbeddingTexts().Distinct().ToList();
    var vectors = await generator.GenerateAsync(texts);

    var cache = new Dictionary<string, float[]>();
    for (var i = 0; i < texts.Count; i++)
    {
        cache[texts[i]] = vectors[i].Vector.ToArray();
    }

    var dimensions = cache.Values.First().Length;
    if (dimensions != NorthPoleContext.EmbeddingDimensions)
    {
        Console.Error.WriteLine(
            $"This model returns {dimensions} dimensions but the columns are vector({NorthPoleContext.EmbeddingDimensions}). " +
            "Change NorthPoleContext and add a migration before re-embedding.");
        return 1;
    }

    var path = Path.Combine(seedFolder, "embeddings.json");
    await File.WriteAllTextAsync(path, JsonSerializer.Serialize(cache));
    Ui.Say($"Wrote {cache.Count} embeddings ({dimensions} dimensions) to {path}.");
    Ui.Say("Rebuild, then run 'reset' to reseed the database with them.");
    return 0;
}

async Task<int> ResetAsync()
{
    await using var db = Workshop.CreateContext();
    await db.Database.EnsureDeletedAsync();
    Ui.Say("Dropped the NorthPole database. The next run rebuilds and reseeds it.");
    return 0;
}

static string? FindSeedFolder()
{
    for (var folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder is not null; folder = folder.Parent)
    {
        var candidate = Path.Combine(folder.FullName, "src", "NorthPole.Data", "Seed");
        if (Directory.Exists(candidate))
        {
            return candidate;
        }
    }

    return null;
}

static int Usage()
{
    Console.WriteLine("""
        Letters to Santa: one table, three shapes of data.

          dotnet run --project src/NorthPole.Workshop                 run all five acts
          dotnet run --project src/NorthPole.Workshop -- act 4        run one act (1 to 5)
          dotnet run --project src/NorthPole.Workshop -- ask "something to catch fish with" --age 8
                                                                      match your own wish (needs Ollama)
          dotnet run --project src/NorthPole.Workshop -- scale 50000  fill the warehouse for act 5
          dotnet run --project src/NorthPole.Workshop -- embed        rebuild the embedding cache (needs Ollama)
          dotnet run --project src/NorthPole.Workshop -- reset        drop the database
        """);
    return 1;
}
