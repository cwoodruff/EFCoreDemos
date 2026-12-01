using Microsoft.Extensions.AI;

namespace NorthPole.Data.Embeddings;

/// <summary>
/// Serves embeddings from the cache that ships with the repo. On a miss it asks the
/// inner generator (Ollama, by default). With no inner generator, a miss is an error
/// that tells you what to do about it.
/// </summary>
public sealed class CachedEmbeddingGenerator(
    IReadOnlyDictionary<string, float[]> cache,
    IEmbeddingGenerator<string, Embedding<float>>? inner = null)
    : IEmbeddingGenerator<string, Embedding<float>>
{
    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var texts = values.ToList();
        var vectors = new float[texts.Count][];
        var misses = new List<int>();

        for (var i = 0; i < texts.Count; i++)
        {
            if (cache.TryGetValue(texts[i], out var hit))
            {
                vectors[i] = hit;
            }
            else
            {
                misses.Add(i);
            }
        }

        if (misses.Count > 0)
        {
            if (inner is null)
            {
                throw new InvalidOperationException(
                    $"{misses.Count} text(s) have no cached embedding and no live model is configured. " +
                    "Start Ollama, run 'ollama pull all-minilm', and try again.");
            }

            var generated = await inner.GenerateAsync(misses.Select(i => texts[i]), options, cancellationToken);
            for (var j = 0; j < misses.Count; j++)
            {
                vectors[misses[j]] = generated[j].Vector.ToArray();
            }
        }

        return new GeneratedEmbeddings<Embedding<float>>(vectors.Select(v => new Embedding<float>(v)));
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : inner?.GetService(serviceType, serviceKey);

    public void Dispose() => inner?.Dispose();
}
