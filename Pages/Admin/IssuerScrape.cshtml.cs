using CardOptimizer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CardOptimizer.Pages.Admin;

public class IssuerScrapeModel : PageModel
{
    private readonly IIssuerCardScraperService _scraper;
    private readonly ILogger<IssuerScrapeModel> _logger;

    public IReadOnlyList<IssuerInfo> Issuers { get; private set; } = [];
    public ScrapeResult? Result { get; private set; }

    public IssuerScrapeModel(IIssuerCardScraperService scraper, ILogger<IssuerScrapeModel> logger)
    {
        _scraper = scraper;
        _logger = logger;
    }

    public void OnGet()
    {
        Issuers = _scraper.Issuers;
    }

    public async Task<IActionResult> OnPostScrapeIssuerAsync(string issuerName)
    {
        Issuers = _scraper.Issuers;
        _logger.LogInformation("Starting issuer scrape for {Issuer}", issuerName);
        var progress = new List<string>();
        Result = await _scraper.ScrapeIssuerAsync(issuerName, new Progress<string>(msg => progress.Add(msg)));
        Result.Log.InsertRange(0, progress);
        return Page();
    }

    public async Task<IActionResult> OnPostScrapeAllAsync()
    {
        Issuers = _scraper.Issuers;
        _logger.LogInformation("Starting full issuer scrape");
        var progress = new List<string>();
        Result = await _scraper.ScrapeAllIssuersAsync(new Progress<string>(msg => progress.Add(msg)));
        Result.Log.InsertRange(0, progress);
        return Page();
    }
}
