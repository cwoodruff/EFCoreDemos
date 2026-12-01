namespace NorthPole.Data.Entities;

/// <summary>
/// The envelope. Everything here is something the elves filter, join, or sort on,
/// so it stays in plain relational columns.
/// </summary>
public class Child
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Age { get; set; }
    public required string Region { get; set; }
    public bool IsNice { get; set; }

    public List<Letter> Letters { get; set; } = [];
}
