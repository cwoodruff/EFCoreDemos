using Microsoft.EntityFrameworkCore;
using NorthPole.Data;

namespace NorthPole.Workshop.Acts;

/// <summary>The letter: a complex type stored as one json column, queried with ordinary LINQ.</summary>
public static class Act2Letter
{
    public static async Task RunAsync(NorthPoleContext db)
    {
        Ui.Act(2, "The letter (complex types as JSON)");

        Ui.Scene("Who promised cookies? (a scalar inside the document)");

        using (SqlEcho.On())
        {
            var cookieKids = await db.Letters
                .Where(l => l.WishList.CookiesPromised)
                .OrderBy(l => l.Child.Name)
                .Select(l => new { l.Child.Name, l.WishList.TopWish })
                .ToListAsync();

            foreach (var kid in cookieKids)
            {
                Ui.Row($"{kid.Name}: {kid.TopWish}");
            }
        }

        Ui.Scene("Who asked for something red? (a collection inside the document)");

        using (SqlEcho.On())
        {
            var redWishes = await db.Letters
                .Where(l => l.WishList.Wishes.Any(w => w.Color == "red"))
                .OrderBy(l => l.Child.Name)
                .Select(l => new { l.Child.Name, l.WishList.TopWish })
                .ToListAsync();

            foreach (var kid in redWishes)
            {
                Ui.Row($"{kid.Name}: {kid.TopWish}");
            }
        }

        Ui.Scene("Timmy's whole letter, materialized back into C# objects");

        var timmy = await db.Letters
            .AsNoTracking()
            .Where(l => l.Child.Name == "Timmy Novak")
            .Select(l => l.WishList)
            .SingleAsync();

        Ui.Row($"Top wish: {timmy.TopWish}");
        Ui.Row($"Cookies promised: {timmy.CookiesPromised}");
        Ui.Row($"Note: {timmy.NoteToSanta}");
        foreach (var wish in timmy.Wishes)
        {
            Ui.Row($"  priority {wish.Priority}: {wish.Item}");
        }
    }
}
