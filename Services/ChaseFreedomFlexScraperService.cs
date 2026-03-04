using CardOptimizer.Data;
using CardOptimizer.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace CardOptimizer.Services;

/// <summary>
/// Scrapes rotating quarterly categories and static rewards for Chase Freedom Flex® from
/// https://www.chase.com/personal/credit-cards/freedom/flex
///
/// HTML structure:
///   Date range text: "earn 5% cash back from January 1, 2026 through March 31, 2026"
///   Rotating category items: <h3>...<span class="mds-title-medium-heavier">Get 5% cash back on Dining</span>...</h3>
///   Static rewards parsed from description text on the page.
/// </summary>
public class ChaseFreedomFlexScraperService : ISpecializedCardScraperService
{
    private const string PageUrl = "https://www.chase.com/personal/credit-cards/freedom/flex";
    public string CardName => "Chase Freedom Flex®";

    // Maps scraped category names → PurchaseCategory. null = skip this entry.
    private static readonly List<(string Keyword, PurchaseCategory? Category)> CategoryKeywords = new()
    {
        ("dining",        PurchaseCategory.Dining),
        ("restaurant",    PurchaseCategory.Dining),
        ("grocery",       PurchaseCategory.Grocery),
        ("supermarket",   PurchaseCategory.Grocery),
        ("gas",           PurchaseCategory.Gas),
        ("drug",          PurchaseCategory.Drugstores),
        ("pharmacy",      PurchaseCategory.Drugstores),
        ("streaming",     PurchaseCategory.Streaming),
        ("travel",        PurchaseCategory.Flight),
        ("hotel",         PurchaseCategory.Hotel),
        ("cruise",        PurchaseCategory.Flight),
        ("airline",       PurchaseCategory.Flight),
        ("home improvement", PurchaseCategory.HomeImprovement),
        ("amazon",        PurchaseCategory.General),
        ("online",        PurchaseCategory.General),
    };

    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ILogger<ChaseFreedomFlexScraperService> _logger;

    public ChaseFreedomFlexScraperService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ILogger<ChaseFreedomFlexScraperService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<ScrapeResult> ScrapeAsync(IProgress<string>? progress = null)
    {
        var result = new ScrapeResult();
        DateTime? startDate = null;
        DateTime? endDate = null;
        var rotatingCategories = new List<PurchaseCategory>();
        var staticRewards = new List<(PurchaseCategory Category, decimal Multiplier, string? MerchantName)>();

        try
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
            var page = await browser.NewPageAsync();
            await page.RouteAsync("**/*", route =>
            {
                var type = route.Request.ResourceType;
                if (type is "image" or "media" or "font" or "stylesheet")
                    return route.AbortAsync();
                return route.ContinueAsync();
            });
            try
            {
                progress?.Report("Loading Chase Freedom Flex page...");
                await page.GotoAsync(PageUrl, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 60000 });
                // Wait for the bonus categories section to be present
                await page.WaitForSelectorAsync("#activate-bonus-categories", new PageWaitForSelectorOptions { Timeout = 30000 });

                var bodyText = await page.InnerTextAsync("body");

                // Parse date range: "from January 1, 2026 through March 31, 2026"
                var dateMatch = Regex.Match(bodyText,
                    @"from\s+([A-Za-z]+ \d{1,2},\s*\d{4})\s+through\s+([A-Za-z]+ \d{1,2},\s*\d{4})",
                    RegexOptions.IgnoreCase);

                if (dateMatch.Success)
                {
                    DateTime.TryParse(dateMatch.Groups[1].Value, out var sd);
                    DateTime.TryParse(dateMatch.Groups[2].Value, out var ed);
                    startDate = sd;
                    endDate = ed;
                    result.Log.Add($"  Date range: {startDate:MM/dd/yyyy} – {endDate:MM/dd/yyyy}");
                }
                else
                {
                    result.Errors.Add("Could not find quarterly date range on page.");
                }

                // Find rotating categories from tab buttons scoped to #activate-bonus-categories
                // Each <li> under that section represents a bonus category tab
                var tabButtons = await page.QuerySelectorAllAsync("#activate-bonus-categories li [data-pt-name]");
                foreach (var btn in tabButtons)
                {
                    var label = (await btn.InnerTextAsync()).Trim();
                    if (string.IsNullOrWhiteSpace(label)) continue;

                    var cat = MapCategory(label);
                    if (cat == null)
                    {
                        result.Log.Add($"  ⚠️ Skipping rotating category: \"{label}\" (no keyword match)");
                        continue;
                    }
                    if (!rotatingCategories.Contains(cat.Value))
                    {
                        rotatingCategories.Add(cat.Value);
                        result.Log.Add($"  Rotating category: {label} → {cat}");
                    }
                }

                // Use hardcoded static rewards (avoids scraping ambiguity with other Chase cards on the page)
                staticRewards = GetStaticRewards();
                foreach (var (cat, mult, merchant) in staticRewards)
                    result.Log.Add($"  Static: {cat} {mult}x{(merchant != null ? $" @ {merchant}" : "")}");
            }
            finally
            {
                await page.CloseAsync();
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Browser error: {ex.Message}");
            _logger.LogError(ex, "Error scraping Chase Freedom Flex page");
            return result;
        }

        await UpsertCardAsync(startDate, endDate, rotatingCategories, staticRewards, result, progress);
        return result;
    }

    private async Task UpsertCardAsync(
        DateTime? startDate,
        DateTime? endDate,
        List<PurchaseCategory> rotatingCategories,
        List<(PurchaseCategory Category, decimal Multiplier, string? MerchantName)> staticRewards,
        ScrapeResult result,
        IProgress<string>? progress)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var bank = await db.Banks.FirstOrDefaultAsync(b => b.Name == "Chase");
        if (bank == null)
        {
            bank = new Bank { Name = "Chase" };
            db.Banks.Add(bank);
            await db.SaveChangesAsync();
        }

        var card = await db.CreditCards
            .Include(c => c.RewardCategories)
            .FirstOrDefaultAsync(c => c.Name == CardName && c.BankId == bank.Id);

        if (card == null)
        {
            card = new CreditCard { Name = CardName, BankId = bank.Id };
            db.CreditCards.Add(card);
            await db.SaveChangesAsync();
            result.Log.Add($"Created card: {CardName}");
        }

        // Replace rotating rewards
        var oldRotating = card.RewardCategories.Where(r => r.IsRotating).ToList();
        db.RewardCategories.RemoveRange(oldRotating);

        if (startDate.HasValue && endDate.HasValue)
        {
            foreach (var cat in rotatingCategories)
            {
                db.RewardCategories.Add(new RewardCategory
                {
                    CreditCardId = card.Id,
                    Category = cat,
                    Multiplier = 5.0m,
                    IsRotating = true,
                    EffectiveStartDate = startDate,
                    EffectiveEndDate = endDate,
                    SourceUrl = PageUrl
                });
            }
        }

        // Replace static rewards
        var oldStatic = card.RewardCategories.Where(r => !r.IsRotating).ToList();
        db.RewardCategories.RemoveRange(oldStatic);

        foreach (var (cat, mult, merchant) in staticRewards)
        {
            db.RewardCategories.Add(new RewardCategory
            {
                CreditCardId = card.Id,
                Category = cat,
                Multiplier = mult,
                IsRotating = false,
                MerchantName = merchant,
                SourceUrl = PageUrl
            });
        }

        await db.SaveChangesAsync();
        result.Updated++;
    }

    private static List<(PurchaseCategory Category, decimal Multiplier, string? MerchantName)> GetStaticRewards() =>
    [
        (PurchaseCategory.Flight,  5.0m, "Chase Travel"),  // through Chase Travel portal
        (PurchaseCategory.Hotel,   5.0m, "Chase Travel"),  // through Chase Travel portal
        (PurchaseCategory.Flight,  1.0m, null),            // all other travel
        (PurchaseCategory.Hotel,   1.0m, null),            // all other travel
        (PurchaseCategory.Dining,      3.0m, null),
        (PurchaseCategory.Drugstores,  3.0m, null),
        (PurchaseCategory.General,     1.0m, null),
    ];

    private static PurchaseCategory? MapCategory(string label)
    {
        var lower = label.ToLowerInvariant();
        foreach (var (keyword, cat) in CategoryKeywords)
            if (lower.Contains(keyword)) return cat;
        return null;
    }
}
