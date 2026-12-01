namespace NorthPole.Data.Entities;

/// <summary>
/// A complex type, not an entity: it has no key and no identity of its own.
/// EF Core 10 maps it to a single json column on the Letters table.
/// </summary>
public class WishList
{
    /// <summary>The one thing the kid wants most, in the mailroom's words.</summary>
    public required string TopWish { get; set; }

    public bool CookiesPromised { get; set; }

    public string? NoteToSanta { get; set; }

    /// <summary>A collection inside the document. Table splitting can't do this; JSON can.</summary>
    public List<Wish> Wishes { get; set; } = [];
}

public class Wish
{
    public required string Item { get; set; }

    /// <summary>1 is "more than anything", 3 is "my sister says this is fine".</summary>
    public int Priority { get; set; }

    public string? Color { get; set; }
}
