using CardOptimizer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CardOptimizer.Pages.Admin;

public class ScrapeModel : PageModel
{
    private readonly ICardScraperService _scraper;
    private readonly ILogger<ScrapeModel> _logger;

    public ScrapeResult? Result { get; private set; }

    public ScrapeModel(ICardScraperService scraper, ILogger<ScrapeModel> logger)
    {
        _scraper = scraper;
        _logger = logger;
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostScrapeLetterAsync(char letter)
    {
        _logger.LogInformation("Starting scrape for letter {Letter}", letter);
        var progress = new List<string>();
        Result = await _scraper.ScrapeLetterAsync(letter, new Progress<string>(msg => progress.Add(msg)));
        Result.Log.InsertRange(0, progress);
        return Page();
    }

    public async Task<IActionResult> OnPostScrapeAllAsync()
    {
        _logger.LogInformation("Starting full scrape");
        var progress = new List<string>();
        Result = await _scraper.ScrapeAllAsync(new Progress<string>(msg => progress.Add(msg)));
        Result.Log.InsertRange(0, progress);
        return Page();
    }
}
