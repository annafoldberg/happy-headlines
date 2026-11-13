using Microsoft.Extensions.Caching.Memory;
using ProfanityService.Persistence.Repositories;

namespace ProfanityService.Caching;

public class ProfanityCache : IProfanityCache
{
    private const string CacheKey = "profanities";

    private readonly IMemoryCache _cache;
    private readonly IProfanityRepository _repository;

    public ProfanityCache(IMemoryCache cache, IProfanityRepository repository)
    {
        _cache = cache;
        _repository = repository;
    }

    public async Task<HashSet<string>> GetTermsAsync(CancellationToken ct)
    {
        return (await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            var profanities = await _repository.GetTermsAsync(ct);

            return profanities.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }))!;
    }
}