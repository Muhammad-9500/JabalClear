using JabalClear.Data.EF;
using JabalClear.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JabalClear.Data.Repositories;

public sealed class TariffRepository : ITariffRepository
{
    private readonly AppDbContext _db;

    public TariffRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TariffSearchResult>> SearchByKeywordAsync(
        string keyword,
        int maxResults = 25,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return Array.Empty<TariffSearchResult>();

        var rows = await _db.TariffKnowledgeBases
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var terms = Tokenize(keyword);
        return rows
            .Select(row => new TariffSearchResult(row, KeywordScore(row, terms)))
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Tariff.Description)
            .Take(Math.Max(1, maxResults))
            .ToArray();
    }

    public async Task<IReadOnlyList<TariffSearchResult>> SearchByEmbeddingAsync(
        IReadOnlyList<double> queryEmbedding,
        int maxResults = 25,
        CancellationToken cancellationToken = default)
    {
        if (queryEmbedding.Count == 0)
            return Array.Empty<TariffSearchResult>();

        var rows = await _db.TariffKnowledgeBases
            .AsNoTracking()
            .Where(row => row.Embedding != null)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new TariffSearchResult(row, CosineSimilarity(queryEmbedding, row.Embedding!)))
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Tariff.Description)
            .Take(Math.Max(1, maxResults))
            .ToArray();
    }

    public async Task<IReadOnlyList<TariffSearchResult>> SearchAsync(
        string? keyword,
        IReadOnlyList<double>? queryEmbedding,
        int maxResults = 25,
        CancellationToken cancellationToken = default)
    {
        var hasKeyword = !string.IsNullOrWhiteSpace(keyword);
        var hasEmbedding = queryEmbedding is { Count: > 0 };

        if (!hasKeyword && !hasEmbedding)
            return Array.Empty<TariffSearchResult>();

        var rows = await _db.TariffKnowledgeBases
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var terms = hasKeyword ? Tokenize(keyword!) : Array.Empty<string>();

        return rows
            .Select(row =>
            {
                var keywordScore = hasKeyword ? KeywordScore(row, terms) : 0;
                var embeddingScore = hasEmbedding && row.Embedding is not null
                    ? CosineSimilarity(queryEmbedding!, row.Embedding)
                    : 0;

                var score = hasKeyword && hasEmbedding
                    ? (keywordScore * 0.35) + (embeddingScore * 0.65)
                    : hasEmbedding ? embeddingScore : keywordScore;

                return new TariffSearchResult(row, score);
            })
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Tariff.Description)
            .Take(Math.Max(1, maxResults))
            .ToArray();
    }

    private static string[] Tokenize(string value)
        => value.Split([' ', ',', '.', ';', ':', '-', '_', '/', '\\'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static double KeywordScore(TariffKnowledgeBase row, IReadOnlyList<string> terms)
    {
        if (terms.Count == 0)
            return 0;

        var description = row.Description;
        var hsCode = row.HsCode;
        var matchedTerms = terms.Count(term =>
            description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            hsCode.Contains(term, StringComparison.OrdinalIgnoreCase));

        return (double)matchedTerms / terms.Count;
    }

    private static double CosineSimilarity(IReadOnlyList<double> left, IReadOnlyList<double> right)
    {
        if (left.Count == 0 || left.Count != right.Count)
            return 0;

        double dotProduct = 0;
        double leftMagnitude = 0;
        double rightMagnitude = 0;

        for (var index = 0; index < left.Count; index++)
        {
            dotProduct += left[index] * right[index];
            leftMagnitude += left[index] * left[index];
            rightMagnitude += right[index] * right[index];
        }

        if (leftMagnitude == 0 || rightMagnitude == 0)
            return 0;

        return dotProduct / (Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude));
    }
}
