using FeatureHubSDK;
using Microsoft.AspNetCore.Mvc;
using NewsletterService.Contracts;
using NewsletterService.Services;

namespace NewsletterService.Controllers;

[ApiController]
[Route("[controller]")]
public class NewslettersController : ControllerBase
{
    private readonly INewsletterService _service;
    private readonly IClientContext _featureHub;

    public NewslettersController(INewsletterService service, IClientContext featureHub)
    {
        _service = service;
        _featureHub = featureHub;
    }

    [HttpGet("{continent}/daily")]
    public async Task<IActionResult> GetDailyNewsletter([FromRoute] Continent continent,
        [FromQuery] DateOnly date, CancellationToken ct)
    {
        var newsletter = await _service.GetDailyNewsletterAsync(continent, date, ct);

        if (newsletter is null) return NoContent();

        return Ok(newsletter);
    }

    [HttpGet("subscribers")]
    public async Task<IActionResult> GetSubscribers(CancellationToken ct)
    {
        if (!_featureHub["SubscriberServiceEnabled"].IsEnabled)
            return NotFound();

        var subscribers = await _service.GetSubscribersAsync(ct);

        return Ok(subscribers);
    }
}