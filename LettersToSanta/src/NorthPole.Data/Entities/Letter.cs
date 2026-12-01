using Microsoft.Data.SqlTypes;

namespace NorthPole.Data.Entities;

/// <summary>
/// One row, three shapes of data: relational columns (the envelope),
/// a JSON document (the wish list), and a vector (what the kid meant).
/// </summary>
public class Letter
{
    public int Id { get; set; }

    public int ChildId { get; set; }
    public Child Child { get; set; } = null!;

    public int Year { get; set; }
    public DateOnly ReceivedOn { get; set; }

    /// <summary>The letter exactly as the kid wrote it.</summary>
    public required string Body { get; set; }

    /// <summary>What the mailroom elves pulled out of the letter. Stored as one json column.</summary>
    public required WishList WishList { get; set; }

    /// <summary>
    /// An embedding of <see cref="WishList.TopWish"/>, not of the whole letter. Stored as vector(384).
    /// </summary>
    public SqlVector<float> Embedding { get; set; }
}
