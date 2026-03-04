using CardOptimizer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CardOptimizer.Pages.Admin;

public class ScrapeModel : PageModel
{
    private readonly ICardScraperService _scraper;
    private readonly IEnumerable<ISpecializedCardScraperService> _specializedScrapers;
    private readonly ILogger<ScrapeModel> _logger;

    public ScrapeResult? Result { get; private set; }
    public IReadOnlySet<char> AllowedLetters { get; private set; } = new HashSet<char>();

    public ScrapeModel(ICardScraperService scraper, IEnumerable<ISpecializedCardScraperService> specializedScrapers, ILogger<ScrapeModel> logger)
    {
        _scraper = scraper;
        _specializedScrapers = specializedScrapers;
        _logger = logger;
    }

    public void OnGet()
    {
        AllowedLetters = _scraper.AllowedLetters;
    }

    public async Task<IActionResult> OnPostScrapeLetterAsync(char letter)
    {
        AllowedLetters = _scraper.AllowedLetters;
        _logger.LogInformation("Starting scrape for letter {Letter}", letter);
        var progress = new List<string>();
        Result = await _scraper.ScrapeLetterAsync(letter, new Progress<string>(msg => progress.Add(msg)));
        Result.Log.InsertRange(0, progress);
        return Page();
    }

    public async Task<IActionResult> OnPostScrapeAllAsync()
    {
        AllowedLetters = _scraper.AllowedLetters;
        _logger.LogInformation("Starting full scrape");
        var progress = new List<string>();
        Result = await _scraper.ScrapeAllAsync(new Progress<string>(msg => progress.Add(msg)));
        Result.Log.InsertRange(0, progress);
        return Page();
    }

    public async Task<IActionResult> OnPostScrapeDiscoverAsync()
    {
        AllowedLetters = _scraper.AllowedLetters;
        return await RunSpecializedScraper("Discover it® Cash Back");
    }

    public async Task<IActionResult> OnPostScrapeChaseFlexAsync()
    {
        AllowedLetters = _scraper.AllowedLetters;
        return await RunSpecializedScraper("Chase Freedom Flex®");
    }

    private async Task<IActionResult> RunSpecializedScraper(string cardName)
    {
        var scraper = _specializedScrapers.FirstOrDefault(s => s.CardName == cardName);
        if (scraper == null)
        {
            Result = new ScrapeResult();
            Result.Errors.Add($"No specialized scraper found for '{cardName}'");
            return Page();
        }
        _logger.LogInformation("Starting specialized scrape for {CardName}", cardName);
        var progress = new List<string>();
        Result = await scraper.ScrapeAsync(new Progress<string>(msg => progress.Add(msg)));
        Result.Log.InsertRange(0, progress);
        return Page();
    }
}
