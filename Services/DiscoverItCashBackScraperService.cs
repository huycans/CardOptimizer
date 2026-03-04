using CardOptimizer.Data;
using CardOptimizer.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace CardOptimizer.Services;

/// <summary>
/// Scrapes rotating quarterly categories for Discover it® Cash Back from
/// https://www.discover.com/credit-cards/cash-back/cashback-calendar.html
///
/// HTML structure:
///   <li data-promoqtr="Q1" data-promoyear=" 2026">
///     <span class="sr-only quarter-dates">January to March 2026</span>
///     <p class="tab-offer-heading text-bold">Grocery Stores, Wholesale Clubs, and Select Streaming Services</p>
///   </li>
/// Skip entries whose heading is "Coming Soon".
/// </summary>
public class DiscoverItCashBackScraperService : ISpecializedCardScraperService
{
    private const string PageUrl = "https://www.discover.com/credit-cards/cash-back/cashback-calendar.html";
    public string CardName => "Discover it® Cash Back";

    private static readonly Dictionary<string, (int StartMonth, int EndMonth)> QuarterMonths = new()
    {
        ["Q1"] = (1, 3),
        ["Q2"] = (4, 6),
        ["Q3"] = (7, 9),
        ["Q4"] = (10, 12),
    };

    // Maps keywords in category text → PurchaseCategory
    private static readonly List<(string Keyword, PurchaseCategory Category)> CategoryKeywords = new()
    {
        ("grocery",        PurchaseCategory.Grocery),
        ("wholesale club", PurchaseCategory.Grocery),
        ("streaming",      PurchaseCategory.Streaming),
        ("restaurant",     PurchaseCategory.Dining),
        ("dining",         PurchaseCategory.Dining),
        ("gas",            PurchaseCategory.Gas),
        ("drug",           PurchaseCategory.Drugstores),
        ("pharmacy",       PurchaseCategory.Drugstores),
        ("travel",         PurchaseCategory.Travel),
        ("hotel",          PurchaseCategory.Travel),
        ("paypal",         PurchaseCategory.General),
        ("amazon",         PurchaseCategory.General),
        ("online",         PurchaseCategory.General),
        ("home improvement", PurchaseCategory.HomeImprovement),
    };

    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ILogger<DiscoverItCashBackScraperService> _logger;

    public DiscoverItCashBackScraperService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ILogger<DiscoverItCashBackScraperService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<ScrapeResult> ScrapeAsync(IProgress<string>? progress = null)
    {
        var result = new ScrapeResult();
        var quarters = new List<(string Quarter, int Year, string CategoryText)>();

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
                progress?.Report("Loading Discover cashback calendar...");
                await page.GotoAsync(PageUrl, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 60000 });

                await page.WaitForSelectorAsync("li[data-promoqtr]", new PageWaitForSelectorOptions { Timeout = 30000 });

                var tabs = await page.QuerySelectorAllAsync("li[data-promoqtr]");
                progress?.Report($"Found {tabs.Count} quarter tabs");

                foreach (var tab in tabs)
                {
                    var qtr = await tab.GetAttributeAsync("data-promoqtr");
                    var yearRaw = await tab.GetAttributeAsync("data-promoyear");
                    if (string.IsNullOrWhiteSpace(qtr) || string.IsNullOrWhiteSpace(yearRaw)) continue;
                    if (!int.TryParse(yearRaw.Trim(), out int year)) continue;

                    var headingEl = await tab.QuerySelectorAsync(".tab-offer-heading");
                    var heading = headingEl != null ? (await headingEl.InnerTextAsync()).Trim() : string.Empty;

                    if (string.IsNullOrWhiteSpace(heading) || heading.Contains("Coming Soon", StringComparison.OrdinalIgnoreCase))
                    {
                        result.Log.Add($"  Skipping {qtr} {year}: {heading}");
                        continue;
                    }

                    quarters.Add((qtr, year, heading));
                    result.Log.Add($"  Found {qtr} {year}: {heading}");
                }
            }
            finally
            {
                await page.CloseAsync();
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Browser error: {ex.Message}");
            _logger.LogError(ex, "Error scraping Discover cashback calendar");
            return result;
        }

        await UpsertRotatingCategoriesAsync(quarters, result, progress);
        return result;
    }

    private async Task UpsertRotatingCategoriesAsync(
        List<(string Quarter, int Year, string CategoryText)> quarters,
        ScrapeResult result,
        IProgress<string>? progress)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var bank = await db.Banks.FirstOrDefaultAsync(b => b.Name == "Discover");
        if (bank == null)
        {
            bank = new Bank { Name = "Discover" };
            db.Banks.Add(bank);
            await db.SaveChangesAsync();
        }

        var card = await db.CreditCards
            .Include(c => c.RewardCategories)
            .FirstOrDefaultAsync(c => c.Name == CardName && c.BankId == bank.Id);

        if (card == null)
        {
            card = new CreditCard { Name = CardName, BankId = bank.Id, Description = "5% cash back on rotating quarterly categories (up to $1,500 each quarter when you activate). 1% on all other purchases." };
            db.CreditCards.Add(card);
            await db.SaveChangesAsync();
            result.Log.Add($"Created card: {CardName}");
        }

        // Replace all existing rotating rewards for this card
        var oldRotating = card.RewardCategories.Where(r => r.IsRotating).ToList();
        db.RewardCategories.RemoveRange(oldRotating);
        await db.SaveChangesAsync();

        foreach (var (quarter, year, categoryText) in quarters)
        {
            if (!QuarterMonths.TryGetValue(quarter, out var months)) continue;

            var startDate = new DateTime(year, months.StartMonth, 1);
            var endDate = new DateTime(year, months.EndMonth, DateTime.DaysInMonth(year, months.EndMonth));

            var categories = MapCategories(categoryText);
            if (categories.Count == 0)
            {
                result.Log.Add($"  ⚠️ Skipping {quarter} {year}: no matching categories for \"{categoryText}\"");
                continue;
            }
            foreach (var cat in categories)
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
                result.Log.Add($"  Added rotating {quarter} {year}: {cat} 5x ({startDate:MM/dd} – {endDate:MM/dd/yyyy})");
            }
        }

        // Ensure 1% base reward exists
        if (!card.RewardCategories.Any(r => !r.IsRotating && r.Category == PurchaseCategory.General))
        {
            db.RewardCategories.Add(new RewardCategory
            {
                CreditCardId = card.Id,
                Category = PurchaseCategory.General,
                Multiplier = 1.0m,
                IsRotating = false,
                SourceUrl = PageUrl
            });
        }

        await db.SaveChangesAsync();
        result.Updated++;
    }

    private static List<PurchaseCategory> MapCategories(string text)
    {
        var lower = text.ToLowerInvariant();
        var result = new HashSet<PurchaseCategory>();

        foreach (var (keyword, category) in CategoryKeywords)
        {
            if (lower.Contains(keyword))
                result.Add(category);
        }

        return result.ToList();
    }
}
