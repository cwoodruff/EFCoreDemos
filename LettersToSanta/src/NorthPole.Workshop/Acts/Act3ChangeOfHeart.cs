using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NorthPole.Data;
using NorthPole.Data.Entities;
using NorthPole.Data.Seed;

namespace NorthPole.Workshop.Acts;

/// <summary>
/// The kid changes their mind. First a one-property patch inside the JSON document, then one
/// ExecuteUpdateAsync that touches a relational column, the document, and the vector together.
/// </summary>
public static class Act3ChangeOfHeart
{
    public static async Task RunAsync(NorthPoleContext db, IEmbeddingGenerator<string, Embedding<float>> embeddings)
    {
        Ui.Act(3, "The kid changes their mind (ExecuteUpdate into JSON)");

        var emma = await db.Letters
            .Where(l => l.Child.Name == "Emma Dubois")
            .Select(l => new { l.Id, l.WishList.TopWish })
            .SingleAsync();

        Ui.Scene($"Emma's letter says: \"{emma.TopWish}\". Best match right now:");
        Ui.Row(await BestToyAsync(db, emma.Id));

        // Rolled back at the end so you can run this act as many times as you like.
        await using var transaction = await db.Database.BeginTransactionAsync();

        Ui.Scene("First, a postcard: \"P.S. I will leave cookies after all.\" One property, one patch:");

        using (SqlEcho.On())
        {
            await db.Letters
                .Where(l => l.Id == emma.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.WishList.CookiesPromised, true));
        }

        Ui.Scene("Then a second letter arrives from Emma:");
        Ui.Row(SeedData.EmmaSecondLetter);

        // The wish changed, so the vector has to change with it.
        var newVector = new SqlVector<float>(await embeddings.GenerateVectorAsync(SeedData.EmmaSecondTopWish));

        Ui.Scene("One statement, three shapes of data:");

        using (SqlEcho.On())
        {
            var rows = await db.Letters
                .Where(l => l.Id == emma.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(l => l.Body, SeedData.EmmaSecondLetter)
                    .SetProperty(l => l.WishList.TopWish, SeedData.EmmaSecondTopWish)
                    .SetProperty(l => l.WishList.NoteToSanta, "Changed her mind. Forget the paints.")
                    .SetProperty(l => l.Embedding, newVector));

            Ui.Row($"{rows} row updated.");
        }

        var after = await db.Letters
            .Where(l => l.Id == emma.Id)
            .Select(l => l.WishList.TopWish)
            .SingleAsync();

        Ui.Scene($"Emma's letter now says: \"{after}\". Best match now:");
        Ui.Row(await BestToyAsync(db, emma.Id));

        Ui.Scene("For comparison, the tracked way: load the letter, add a wish, SaveChanges");

        var tracked = await db.Letters.SingleAsync(l => l.Id == emma.Id);
        tracked.WishList.Wishes.Add(new Wish { Item = "An apron", Priority = 2 });

        using (SqlEcho.On())
        {
            await db.SaveChangesAsync();
        }

        Ui.Say("The whole document goes back as one parameter, not just the new wish.");

        db.ChangeTracker.Clear();
        await transaction.RollbackAsync();
        Ui.Say("(Rolled back, so Emma's original letter is waiting for the next run.)");
    }

    private static async Task<string> BestToyAsync(NorthPoleContext db, int letterId)
    {
        // Column-to-column distance: the letter's vector against every toy's vector, all in SQL.
        return await db.Letters
            .Where(l => l.Id == letterId)
            .Select(l => db.Toys
                .OrderBy(t => EF.Functions.VectorDistance("cosine", t.Embedding, l.Embedding))
                .Select(t => t.Name)
                .First())
            .SingleAsync();
    }
}
