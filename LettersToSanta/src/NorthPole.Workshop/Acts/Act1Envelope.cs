using Microsoft.EntityFrameworkCore;
using NorthPole.Data;

namespace NorthPole.Workshop.Acts;

/// <summary>The envelope: plain relational columns for the things you filter and join on.</summary>
public static class Act1Envelope
{
    public static async Task RunAsync(NorthPoleContext db)
    {
        Ui.Act(1, "The envelope (relational)");

        Ui.Scene("Which nice kids does the Great Lakes workshop deliver to?");

        const string region = "Great Lakes";

        using (SqlEcho.On())
        {
            var kids = await db.Children
                .Where(c => c.Region == region && c.IsNice)
                .OrderBy(c => c.Name)
                .Select(c => new { c.Name, c.Age })
                .ToListAsync();

            foreach (var kid in kids)
            {
                Ui.Row($"{kid.Name}, age {kid.Age}");
            }
        }

        Ui.Scene("And who is on the other list?");

        var naughty = await db.Children
            .Where(c => !c.IsNice)
            .OrderBy(c => c.Name)
            .Select(c => new { c.Name, c.Region })
            .ToListAsync();

        foreach (var kid in naughty)
        {
            Ui.Row($"{kid.Name} ({kid.Region})");
        }
    }
}
