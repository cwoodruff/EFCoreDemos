using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NorthPole.Data.Entities;

namespace NorthPole.Data.Seed;

public static class Seeder
{
    /// <summary>Loads the toy catalog and the mailbag. Does nothing if the workshop is already stocked.</summary>
    public static async Task<bool> SeedAsync(
        NorthPoleContext db,
        IEmbeddingGenerator<string, Embedding<float>> embeddings,
        CancellationToken cancellationToken = default)
    {
        if (await db.Toys.AnyAsync(cancellationToken))
        {
            return false;
        }

        var toyVectors = await embeddings.GenerateAsync(
            SeedData.Toys.Select(t => t.EmbeddingText), cancellationToken: cancellationToken);

        db.Toys.AddRange(SeedData.Toys.Select((t, i) => new Toy
        {
            Name = t.Name,
            Description = t.Description,
            Category = t.Category,
            MinAge = t.MinAge,
            MaxAge = t.MaxAge,
            InStock = t.InStock,
            Embedding = new SqlVector<float>(toyVectors[i].Vector)
        }));

        // Embed what the kid asked for, not the whole letter. Act 4 shows what happens otherwise.
        var letterVectors = await embeddings.GenerateAsync(
            SeedData.Letters.Select(l => l.WishList.TopWish), cancellationToken: cancellationToken);

        db.Children.AddRange(SeedData.Letters.Select((l, i) => new Child
        {
            Name = l.Name,
            Age = l.Age,
            Region = l.Region,
            IsNice = l.IsNice,
            Letters =
            [
                new Letter
                {
                    Year = SeedData.Year,
                    ReceivedOn = l.ReceivedOn,
                    Body = l.Body,
                    WishList = l.WishList,
                    Embedding = new SqlVector<float>(letterVectors[i].Vector)
                }
            ]
        }));

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
