namespace ProfanityService.Caching;

public interface IProfanityCache
{
    Task<HashSet<string>> GetTermsAsync(CancellationToken ct);
}