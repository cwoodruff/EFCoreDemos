using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using NorthPole.Data;
using NorthPole.Data.Embeddings;
using NorthPole.Data.Seed;
using OllamaSharp;

namespace NorthPole.Workshop;

/// <summary>Configuration and wiring. One place, no container, on purpose.</summary>
public static class Workshop
{
    public static IConfiguration Configuration { get; } = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .AddEnvironmentVariables()
        .Build();

    public static NorthPoleContext CreateContext()
    {
        var connectionString = Configuration.GetConnectionString("NorthPole")
            ?? throw new InvalidOperationException("ConnectionStrings:NorthPole is not set.");

        var options = new DbContextOptionsBuilder<NorthPoleContext>()
            // EF Core 10 assumes compatibility level 150 unless told otherwise.
            // 170 is SQL Server 2025, and it is what turns on the native json type.
            .UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(170))
            .AddInterceptors(SqlEcho.Instance)
            .Options;

        return new NorthPoleContext(options);
    }

    public static OllamaApiClient CreateOllama() => new(
        new Uri(Configuration["Ollama:Endpoint"] ?? "http://10.0.0.186:11434"),
        Configuration["Ollama:Model"] ?? "all-minilm");

    /// <summary>Cache first, Ollama only when a text isn't in the cache.</summary>
    public static IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator() =>
        new CachedEmbeddingGenerator(SeedData.Embeddings, CreateOllama());
}

/// <summary>Lets 'dotnet ef' build the context the same way the app does.</summary>
public sealed class NorthPoleContextFactory : IDesignTimeDbContextFactory<NorthPoleContext>
{
    public NorthPoleContext CreateDbContext(string[] args) => Workshop.CreateContext();
}
