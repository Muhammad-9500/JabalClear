using JabalClear.Data.Entities;

namespace JabalClear.Data.Repositories;

public interface ITariffRepository
{
    Task<IReadOnlyList<TariffSearchResult>> SearchByKeywordAsync(
        string keyword,
        int maxResults = 25,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TariffSearchResult>> SearchByEmbeddingAsync(
        IReadOnlyList<double> queryEmbedding,
        int maxResults = 25,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TariffSearchResult>> SearchAsync(
        string? keyword,
        IReadOnlyList<double>? queryEmbedding,
        int maxResults = 25,
        CancellationToken cancellationToken = default);
}

public sealed record TariffSearchResult(TariffKnowledgeBase Tariff, double Score);
