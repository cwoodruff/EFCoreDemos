using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NorthPole.Data;

namespace NorthPole.Workshop.Acts;

/// <summary>What the kid meant: vector search, then vector search with relational filters in front of it.</summary>
public static class Act4Meaning
{
    public static async Task RunAsync(NorthPoleContext db, IEmbeddingGenerator<string, Embedding<float>> embeddings)
    {
        Ui.Act(4, "What the kid meant (vector search)");

        await FirstTryAsync(db, embeddings);
        await NearestToysAsync(db, "Timmy Novak");
        await FilterThenRankAsync(db, "Priya Raman");
        await WholeListAsync(db);
    }

    /// <summary>
    /// The mistake worth making once: embed the whole letter. Everything the kid mentioned
    /// in passing gets a vote, and sometimes it wins.
    /// </summary>
    private static async Task FirstTryAsync(NorthPoleContext db, IEmbeddingGenerator<string, Embedding<float>> embeddings)
    {
        Ui.Scene("First try: embed the whole letter, and take the nearest toy that fits the kid's age");

        string[] kids = ["Timmy Novak", "Lucas Silva", "Lars Eriksson"];

        foreach (var name in kids)
        {
            var letter = await db.Letters
                .Where(l => l.Child.Name == name)
                .Select(l => new { l.Body, l.Child.Age })
                .SingleAsync();

            var wholeLetter = new SqlVector<float>(await embeddings.GenerateVectorAsync(letter.Body));

            var gift = await db.Toys
                .Where(t => t.InStock > 0 && t.MinAge <= letter.Age && t.MaxAge >= letter.Age)
                .OrderBy(t => EF.Functions.VectorDistance("cosine", t.Embedding, wholeLetter))
                .Select(t => t.Name)
                .FirstAsync();

            Ui.Row($"\"{letter.Body}\"");
            Ui.Row($"  -> {gift}");
            Console.WriteLine();
        }

        Ui.Say("Timmy's sister wins. So the Embedding column holds the top wish instead of the whole letter.");
    }

    private static async Task NearestToysAsync(NorthPoleContext db, string childName)
    {
        var letter = await db.Letters
            .Where(l => l.Child.Name == childName)
            .Select(l => new { l.WishList.TopWish, l.Embedding })
            .SingleAsync();

        Ui.Scene($"Second try. {childName}'s top wish: \"{letter.TopWish}\"");
        Ui.Say("The five nearest toys, by cosine distance:");

        using (SqlEcho.On())
        {
            var toys = await db.Toys
                .Select(t => new
                {
                    t.Name,
                    t.Description,
                    Distance = EF.Functions.VectorDistance("cosine", t.Embedding, letter.Embedding)
                })
                .OrderBy(t => t.Distance)
                .Take(5)
                .ToListAsync();

            foreach (var toy in toys)
            {
                Ui.Row($"{toy.Distance:0.000}  {toy.Name}: {toy.Description}");
            }
        }
    }

    private static async Task FilterThenRankAsync(NorthPoleContext db, string childName)
    {
        var letter = await db.Letters
            .Where(l => l.Child.Name == childName)
            .Select(l => new { l.WishList.TopWish, l.Embedding, l.Child.Age })
            .SingleAsync();

        Ui.Scene($"{childName}, age {letter.Age}. Top wish: \"{letter.TopWish}\"");
        Ui.Say("Nearest toys, by meaning alone:");

        var byMeaning = await db.Toys
            .Select(t => new
            {
                t.Name, t.MinAge, t.MaxAge,
                Distance = EF.Functions.VectorDistance("cosine", t.Embedding, letter.Embedding)
            })
            .OrderBy(t => t.Distance)
            .Take(3)
            .ToListAsync();

        foreach (var toy in byMeaning)
        {
            Ui.Row($"{toy.Distance:0.000}  {toy.Name} (ages {toy.MinAge} to {toy.MaxAge})");
        }

        Ui.Scene($"Same question, but only toys in stock that suit a {letter.Age}-year-old:");

        using (SqlEcho.On())
        {
            var suitable = await db.Toys
                .Where(t => t.InStock > 0 && t.MinAge <= letter.Age && t.MaxAge >= letter.Age)
                .Select(t => new
                {
                    t.Name, t.MinAge, t.MaxAge,
                    Distance = EF.Functions.VectorDistance("cosine", t.Embedding, letter.Embedding)
                })
                .OrderBy(t => t.Distance)
                .Take(3)
                .ToListAsync();

            foreach (var toy in suitable)
            {
                Ui.Row($"{toy.Distance:0.000}  {toy.Name} (ages {toy.MinAge} to {toy.MaxAge})");
            }
        }
    }

    /// <summary>
    /// The whole post in one query: relational filters (nice kids, toys in stock, right age),
    /// a value pulled out of the JSON document, and a vector ranking.
    /// </summary>
    private static async Task WholeListAsync(NorthPoleContext db)
    {
        Ui.Scene("Santa's whole list in one query: every nice kid, their top wish, and the best toy for them");

        using (SqlEcho.On())
        {
            var list = await db.Letters
                .Where(l => l.Child.IsNice)
                .OrderBy(l => l.Child.Name)
                .Select(l => new
                {
                    l.Child.Name,
                    l.Child.Age,
                    l.WishList.TopWish,
                    Gift = db.Toys
                        .Where(t => t.InStock > 0 && t.MinAge <= l.Child.Age && t.MaxAge >= l.Child.Age)
                        .OrderBy(t => EF.Functions.VectorDistance("cosine", t.Embedding, l.Embedding))
                        .Select(t => t.Name)
                        .First()
                })
                .ToListAsync();

            foreach (var row in list)
            {
                Ui.Row($"{row.Name,-15} {row.Age,2}  {row.TopWish,-48} -> {row.Gift}");
            }
        }
    }
}
