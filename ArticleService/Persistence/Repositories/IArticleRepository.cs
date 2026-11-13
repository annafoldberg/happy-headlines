using ArticleService.Entities;
using ArticleService.Routing;

namespace ArticleService.Persistence.Repositories;

public interface IArticleRepository
{
    Task AddAsync(Continent continent, Article article, CancellationToken ct);
    Task<IReadOnlyList<Article>> GetRecentAsync(Continent continent, DateTime fromUtc, DateTime updatedSinceUtc, CancellationToken ct);
    Task<Article?> GetByPublicIdAsync(Continent continent, Guid id, CancellationToken ct);
    Task<Article?> GetRandomByDateAsync(Continent continent, DateOnly publicationDate, CancellationToken ct);
    Task UpdateAsync(Continent continent, Article article, CancellationToken ct);
    Task DeleteAsync(Continent continent, Article article, CancellationToken ct);
}