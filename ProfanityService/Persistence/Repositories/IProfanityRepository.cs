namespace ProfanityService.Persistence.Repositories;

public interface IProfanityRepository
{
    Task<IReadOnlyCollection<string>> GetTermsAsync(CancellationToken ct);
}