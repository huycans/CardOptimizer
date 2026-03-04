using CardOptimizer.Data;
using CardOptimizer.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace CardOptimizer.Services;

public class CardRatingsIssuerScraperService : IIssuerCardScraperService
{
    private static readonly List<IssuerInfo> _issuers =
    [
        new("Chase",            "https://www.cardratings.com/credit-cards/issuer/chase"),
        new("American Express", "https://www.cardratings.com/credit-cards/issuer/american-express"),
        new("Wells Fargo",      "https://www.cardratings.com/credit-cards/issuer/wells-fargo"),
        new("Discover",         "https://www.cardratings.com/credit-cards/issuer/discover-card"),
        new("Capital One",      "https://www.cardratings.com/credit-cards/issuer/capitalone"),
    ];

    public IReadOnlyList<IssuerInfo> Issuers => _issuers;

    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly RewardParserService _rewardParser;
    private readonly ILogger<CardRatingsIssuerScraperService> _logger;

    public CardRatingsIssuerScraperService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        RewardParserService rewardParser,
        ILogger<CardRatingsIssuerScraperService> logger)
    {
        _dbFactory = dbFactory;
        _rewardParser = rewardParser;
        _logger = logger;
    }

    public async Task<ScrapeResult> ScrapeAllIssuersAsync(IProgress<string>? progress = null)
    {
        var total = new ScrapeResult();
        foreach (var issuer in _issuers)
        {
            progress?.Report($"=== Scraping {issuer.Name} ===");
            var result = await ScrapeIssuerAsync(issuer.Name, progress);
            total.Added += result.Added;
            total.Updated += result.Updated;
            total.Skipped += result.Skipped;
            total.Errors.AddRange(result.Errors);
            total.Log.AddRange(result.Log);
        }
        return total;
    }

    public async Task<ScrapeResult> ScrapeIssuerAsync(string issuerName, IProgress<string>? progress = null)
    {
        var result = new ScrapeResult();

        var issuer = _issuers.FirstOrDefault(i => i.Name.Equals(issuerName, StringComparison.OrdinalIgnoreCase));
        if (issuer == null)
        {
            result.Errors.Add($"Unknown issuer: '{issuerName}'");
            return result;
        }

        List<ScrapedCardData> scraped = new();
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
                progress?.Report($"[{issuer.Name}] Loading issuer page...");
                await page.GotoAsync(issuer.Url, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle, Timeout = 60000 });

                // Wait for at least one card listing to render
                try
                {
                    await page.WaitForSelectorAsync(".sh-listing", new PageWaitForSelectorOptions { Timeout = 30000 });
                }
                catch
                {
                    result.Log.Add($"[{issuer.Name}] No .sh-listing elements found after page load.");
                    return result;
                }

                // Click "See More" until all cards are loaded
                int clickCount = 0;
                while (true)
                {
                    var seeMoreWrapper = await page.QuerySelectorAsync(".sh-see-more-wrapper");
                    if (seeMoreWrapper == null) break;

                    var isVisible = await seeMoreWrapper.IsVisibleAsync();
                    if (!isVisible) break;

                    var carrier = await page.QuerySelectorAsync("#sh-see-more-carrier");
                    if (carrier == null) break;

                    clickCount++;
                    progress?.Report($"[{issuer.Name}] Clicking 'See More' (batch {clickCount})...");
                    await carrier.ClickAsync();

                    // Wait for spinner to appear then disappear
                    try
                    {
                        await page.WaitForSelectorAsync(".sh-loader", new PageWaitForSelectorOptions
                        {
                            State = WaitForSelectorState.Visible,
                            Timeout = 5000
                        });
                    }
                    catch { /* spinner may flash too fast */ }

                    try
                    {
                        await page.WaitForSelectorAsync(".sh-loader", new PageWaitForSelectorOptions
                        {
                            State = WaitForSelectorState.Hidden,
                            Timeout = 30000
                        });
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"[{issuer.Name}] Loader did not hide after click {clickCount}: {ex.Message}");
                        break;
                    }
                }

                if (clickCount > 0)
                    progress?.Report($"[{issuer.Name}] Finished loading — clicked 'See More' {clickCount} time(s)");

                // Scrape all card blocks on page
                var cards = await page.QuerySelectorAllAsync(".sh-listing");
                progress?.Report($"[{issuer.Name}] Found {cards.Count} card blocks");

                foreach (var card in cards)
                {
                    try
                    {
                        var data = await ExtractCardDataAsync(card, issuer);
                        if (data == null) continue;
                        scraped.Add(data);
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"[{issuer.Name}] Error extracting card: {ex.Message}");
                    }
                }
            }
            finally
            {
                await page.CloseAsync();
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"[{issuer.Name}] Fatal error: {ex.Message}");
            _logger.LogError(ex, "Error scraping issuer {Issuer}", issuer.Name);
            return result;
        }

        var dbResult = await UpsertCardsAsync(scraped, issuer.Name, progress);
        result.Added += dbResult.Added;
        result.Updated += dbResult.Updated;
        result.Skipped += dbResult.Skipped;
        result.Errors.AddRange(dbResult.Errors);
        result.Log.AddRange(dbResult.Log);

        return result;
    }

    private async Task<ScrapedCardData?> ExtractCardDataAsync(IElementHandle card, IssuerInfo issuer)
    {
        // Card name from title attribute on .sh-title element
        var titleEl = await card.QuerySelectorAsync(".sh-title");
        var cardName = titleEl != null ? (await titleEl.GetAttributeAsync("title") ?? string.Empty).Trim() : string.Empty;
        if (string.IsNullOrWhiteSpace(cardName)) return null;

        // Rewards text: prefer full tooltip text inside .sh-rewards, fall back to .sub-title
        var rewardsEl = await card.QuerySelectorAsync(".sh-rewards .sh-tooltip-popup");
        if (rewardsEl == null)
            rewardsEl = await card.QuerySelectorAsync(".sh-rewards .sub-title");
        var rewardsText = rewardsEl != null ? (await rewardsEl.InnerTextAsync()).Trim() : string.Empty;
        if (rewardsText == "None") rewardsText = string.Empty;

        // Full description from additional details bullets
        var detailsEl = await card.QuerySelectorAsync(".sh-additional-details-desc");
        string? description = null;
        if (detailsEl != null)
        {
            var bullets = await detailsEl.QuerySelectorAllAsync("li");
            var lines = new List<string>();
            foreach (var li in bullets)
                lines.Add((await li.InnerTextAsync()).Trim());
            description = string.Join(" ", lines);
        }
        description ??= rewardsText;

        var rewards = !string.IsNullOrWhiteSpace(rewardsText)
            ? _rewardParser.ParseRewards(rewardsText)
            : new List<ScrapedReward>();

        return new ScrapedCardData
        {
            CardName = cardName,
            BankName = issuer.Name,
            Description = description,
            ReviewUrl = issuer.Url,
            CardType = null,
            Rewards = rewards
        };
    }

    private async Task<ScrapeResult> UpsertCardsAsync(List<ScrapedCardData> cards, string bankName, IProgress<string>? progress)
    {
        var result = new ScrapeResult();
        await using var db = await _dbFactory.CreateDbContextAsync();

        // Ensure bank exists
        var bank = await db.Banks.FirstOrDefaultAsync(b => b.Name == bankName);
        if (bank == null)
        {
            bank = new Bank { Name = bankName };
            db.Banks.Add(bank);
            await db.SaveChangesAsync();
            result.Log.Add($"Added bank: {bankName}");
        }

        foreach (var data in cards)
        {
            try
            {
                var card = await db.CreditCards
                    .Include(c => c.RewardCategories)
                    .FirstOrDefaultAsync(c => c.Name == data.CardName && c.BankId == bank.Id);

                bool isNew = card == null;
                if (isNew)
                {
                    card = new CreditCard { Name = data.CardName, BankId = bank.Id };
                    db.CreditCards.Add(card);
                }

                card!.Description = data.Description;
                await db.SaveChangesAsync();

                if (data.Rewards.Any())
                {
                    var oldRewards = card.RewardCategories.Where(r => !r.IsRotating).ToList();
                    db.RewardCategories.RemoveRange(oldRewards);

                    foreach (var reward in data.Rewards)
                    {
                        var category = _rewardParser.MapToPurchaseCategory(reward.Category);
                        if (category == null) continue;

                        db.RewardCategories.Add(new RewardCategory
                        {
                            CreditCardId = card.Id,
                            Category = category.Value,
                            Multiplier = reward.Multiplier,
                            IsRotating = false,
                            MerchantName = reward.MerchantName,
                            SourceUrl = data.ReviewUrl
                        });
                    }

                    await db.SaveChangesAsync();
                }

                if (isNew)
                {
                    result.Added++;
                    result.Log.Add($"  Added: {data.CardName}");
                }
                else
                {
                    result.Updated++;
                    result.Log.Add($"  Updated: {data.CardName}");
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"DB error for '{data.CardName}': {ex.Message}");
            }
        }

        return result;
    }
}
