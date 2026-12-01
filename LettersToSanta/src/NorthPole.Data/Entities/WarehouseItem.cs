using Microsoft.Data.SqlTypes;

namespace NorthPole.Data.Entities;

/// <summary>
/// Filler rows for the Christmas Eve scale test. Nothing reads this table
/// except the "scale" command and Act 5.
/// </summary>
public class WarehouseItem
{
    public int Id { get; set; }
    public required string Sku { get; set; }
    public SqlVector<float> Embedding { get; set; }
}
