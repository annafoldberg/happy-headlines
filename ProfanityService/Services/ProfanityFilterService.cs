using System.Text.RegularExpressions;
using ProfanityService.Caching;
using ProfanityService.Contracts;

namespace ProfanityService.Services;

public class ProfanityFilterService : IProfanityFilterService
{
    private readonly IProfanityCache _cache;

    public ProfanityFilterService(IProfanityCache cache)
    {
        _cache = cache;
    }

    public async Task<FilterContentResponse> FilterContentAsync(FilterContentRequest request, CancellationToken ct)
    {
        var profanities = await _cache.GetTermsAsync(ct);
        
        var filteredContent = Regex.Replace(
            request.Content,
            @"\b[\p{L}']+\b",
            match => profanities.Contains(match.Value)
                ? new string('*', match.Value.Length)
                : match.Value);

        return new FilterContentResponse { Content = filteredContent };
    }
}