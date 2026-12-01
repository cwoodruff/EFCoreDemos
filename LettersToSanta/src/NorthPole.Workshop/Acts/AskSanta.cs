using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NorthPole.Data;

namespace NorthPole.Workshop.Acts;

/// <summary>
/// Write your own wish. This one needs a live model, because nobody cached yours.
/// Keep it to the wish itself: Act 4 shows what a whole letter does to the match.
/// </summary>
public static class AskSanta
{
    public static async Task RunAsync(
        NorthPoleContext db, IEmbeddingGenerator<string, Embedding<float>> embeddings, string wish, int? age)
    {
        Ui.Scene("Your wish:");
        Ui.Row(wish);

        var vector = new SqlVector<float>(await embeddings.GenerateVectorAsync(wish));

        var toys = db.Toys.Where(t => t.InStock > 0);
        if (age is { } years)
        {
            toys = toys.Where(t => t.MinAge <= years && t.MaxAge >= years);
        }

        var matches = await toys
            .Select(t => new
            {
                t.Name, t.Description,
                Distance = EF.Functions.VectorDistance("cosine", t.Embedding, vector)
            })
            .OrderBy(t => t.Distance)
            .Take(5)
            .ToListAsync();

        Ui.Scene(age is null ? "The elves suggest:" : $"For age {age}, the elves suggest:");
        foreach (var toy in matches)
        {
            Ui.Row($"{toy.Distance:0.000}  {toy.Name}: {toy.Description}");
        }
    }
}
