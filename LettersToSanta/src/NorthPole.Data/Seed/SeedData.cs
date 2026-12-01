using System.Reflection;
using System.Text.Json;
using NorthPole.Data.Entities;

namespace NorthPole.Data.Seed;

public sealed record ToySeed(string Name, string Description, string Category, int MinAge, int MaxAge, int InStock)
{
    /// <summary>The text that gets embedded for a toy.</summary>
    public string EmbeddingText => SeedData.ToyText(Name, Description);
}

public sealed record LetterSeed(
    string Name, int Age, string Region, bool IsNice, DateOnly ReceivedOn, string Body, WishList WishList);

/// <summary>
/// The toy catalog, the mailbag, and the precomputed embeddings all ship inside this assembly,
/// so the demo runs with no model and no API key.
/// </summary>
public static class SeedData
{
    public const int Year = 2026;

    /// <summary>Emma's second letter, used by Act 3.</summary>
    public const string EmmaSecondLetter =
        "Dear Santa, I changed my mind. Forget the paints. I want to make bowls and cups " +
        "out of clay and spin them on a wheel like the lady at the market. Merci again.";

    /// <summary>What the mailroom elves wrote down after reading Emma's second letter.</summary>
    public const string EmmaSecondTopWish = "Something for making bowls and cups out of clay";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<ToySeed> Toys { get; } = Load<List<ToySeed>>("toys.json");

    public static IReadOnlyList<LetterSeed> Letters { get; } = Load<List<LetterSeed>>("letters.json");

    public static IReadOnlyDictionary<string, float[]> Embeddings { get; } =
        Load<Dictionary<string, float[]>>("embeddings.json");

    public static string ToyText(string name, string description) => $"{name}. {description}";

    /// <summary>Every text the demo needs a vector for.</summary>
    public static IEnumerable<string> AllEmbeddingTexts() =>
        Toys.Select(t => t.EmbeddingText)
            .Concat(Letters.Select(l => l.WishList.TopWish))
            // Whole-letter vectors are only used by Act 4's "first try", to show why they lose.
            .Concat(Letters.Select(l => l.Body))
            .Append(EmmaSecondTopWish);

    private static T Load<T>(string fileName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith($".Seed.{fileName}", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        return JsonSerializer.Deserialize<T>(stream, Json)
               ?? throw new InvalidOperationException($"Seed file {fileName} is empty.");
    }
}
