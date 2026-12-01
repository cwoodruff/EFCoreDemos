using Microsoft.Data.SqlTypes;

namespace NorthPole.Data.Entities;

public class Toy
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public int MinAge { get; set; }
    public int MaxAge { get; set; }
    public int InStock { get; set; }

    /// <summary>An embedding of "Name. Description". Stored as vector(384).</summary>
    public SqlVector<float> Embedding { get; set; }
}
