using Microsoft.EntityFrameworkCore;
using NorthPole.Data.Entities;

namespace NorthPole.Data;

public class NorthPoleContext(DbContextOptions<NorthPoleContext> options) : DbContext(options)
{
    /// <summary>
    /// all-minilm produces 384 numbers per text. Change the model and this changes with it,
    /// which means a migration and a full re-embed.
    /// </summary>
    public const int EmbeddingDimensions = 384;

    private const string VectorColumn = "vector(384)";

    public DbSet<Child> Children => Set<Child>();
    public DbSet<Letter> Letters => Set<Letter>();
    public DbSet<Toy> Toys => Set<Toy>();
    public DbSet<WarehouseItem> WarehouseItems => Set<WarehouseItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Child>(child =>
        {
            child.Property(c => c.Name).HasMaxLength(100);
            child.Property(c => c.Region).HasMaxLength(50);
            child.HasIndex(c => new { c.Region, c.IsNice });
        });

        modelBuilder.Entity<Letter>(letter =>
        {
            letter.HasOne(l => l.Child)
                .WithMany(c => c.Letters)
                .HasForeignKey(l => l.ChildId);

            // One letter per kid per year. The elves are strict about this.
            letter.HasIndex(l => new { l.ChildId, l.Year }).IsUnique();

            // The letter: a complex type stored as a single json column.
            letter.ComplexProperty(l => l.WishList, wishList => wishList.ToJson());

            // The meaning.
            letter.Property(l => l.Embedding).HasColumnType(VectorColumn);
        });

        modelBuilder.Entity<Toy>(toy =>
        {
            toy.Property(t => t.Name).HasMaxLength(100);
            toy.Property(t => t.Description).HasMaxLength(400);
            toy.Property(t => t.Category).HasMaxLength(40);
            toy.Property(t => t.Embedding).HasColumnType(VectorColumn);
        });

        modelBuilder.Entity<WarehouseItem>(item =>
        {
            item.Property(i => i.Sku).HasMaxLength(40);
            item.Property(i => i.Embedding).HasColumnType(VectorColumn);
        });
    }
}
