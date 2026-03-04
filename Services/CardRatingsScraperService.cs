using CardOptimizer.Data;
using CardOptimizer.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace CardOptimizer.Services;

public class CardRatingsScraperService : ICardScraperService
{
    private const string BaseUrl = "https://www.cardratings.com/credit-card-list.html";

    // Only scrape letters where supported banks have cards
    private static readonly HashSet<char> _allowedLetters = new()
    {
        'A', 'B', 'C', 'D', 'H', 'I', 'M', 'P', 'S', 'T', 'U', 'W'
    };

    public IReadOnlySet<char> AllowedLetters => _allowedLetters;

    private static readonly HashSet<string> SupportedBanks = new(StringComparer.OrdinalIgnoreCase)
    {
        "american express", "amex",
        "bilt", "bilt rewards",
        "chase",
        "citi", "citibank",
        "capital one",
        "discover",
        "bank of america",
        "wells fargo"
    };

    private static readonly Dictionary<string, string> BankNameNormalized = new(StringComparer.OrdinalIgnoreCase)
    {
        ["american express"] = "American Express",
        ["amex"] = "American Express",
        ["bilt"] = "Bilt",
        ["bilt rewards"] = "Bilt",
        ["chase"] = "Chase",
        ["citi"] = "Citi",
        ["citibank"] = "Citi",
        ["capital one"] = "Capital One",
        ["discover"] = "Discover",
        ["bank of america"] = "Bank of America",
        ["wells fargo"] = "Wells Fargo"
    };

    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly RewardParserService _rewardParser;
    private readonly ILogger<CardRatingsScraperService> _logger;

    public CardRatingsScraperService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        RewardParserService rewardParser,
        ILogger<CardRatingsScraperService> logger)
    {
        _dbFactory = dbFactory;
        _rewardParser = rewardParser;
        _logger = logger;
    }

    public async Task<ScrapeResult> ScrapeAllAsync(IProgress<string>? progress = null)
    {
        var total = new ScrapeResult();
        foreach (char letter in AllowedLetters.OrderBy(c => c))
        {
            progress?.Report($"Scraping letter {letter}...");
            var result = await ScrapeLetterAsync(letter, progress);
            total.Added += result.Added;
            total.Updated += result.Updated;
            total.Skipped += result.Skipped;
            total.Errors.AddRange(result.Errors);
            total.Log.AddRange(result.Log);
        }
        return total;
    }

    public async Task<ScrapeResult> ScrapeLetterAsync(char letter, IProgress<string>? progress = null)
    {
        var result = new ScrapeResult();
        letter = char.ToUpper(letter);

        if (!AllowedLetters.Contains(letter))
        {
            result.Log.Add($"[{letter}] Skipped — not in allowed letters list.");
            return result;
        }

        var url = $"{BaseUrl}#div_{letter}";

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
                progress?.Report($"[{letter}] Loading base page...");
                await page.GotoAsync(BaseUrl, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle, Timeout = 60000 });

                // Click the letter tab to trigger AJAX load for this letter
                progress?.Report($"[{letter}] Clicking letter tab...");
                var letterLink = await page.QuerySelectorAsync($"a.div_{letter}[href='#div_{letter}']");
                if (letterLink == null)
                {
                    result.Log.Add($"[{letter}] Letter tab link not found on page.");
                    return result;
                }
                await letterLink.ClickAsync();

                // Wait for the loader to appear then disappear
                try
                {
                    await page.WaitForSelectorAsync("#loader .imgLoad", new PageWaitForSelectorOptions
                    {
                        State = WaitForSelectorState.Visible,
                        Timeout = 5000
                    });
                    await page.WaitForSelectorAsync("#loader .imgLoad", new PageWaitForSelectorOptions
                    {
                        State = WaitForSelectorState.Hidden,
                        Timeout = 30000
                    });
                }
                catch
                {
                    // Loader may flash too fast to catch — wait for cards directly
                }

                // Wait for JS-rendered card blocks under this letter's section
                try
                {
                    await page.WaitForSelectorAsync($"#div_{letter} .CardDetails", new PageWaitForSelectorOptions { Timeout = 30000 });
                }
                catch
                {
                    result.Log.Add($"[{letter}] No .CardDetails found after clicking letter tab.");
                    return result;
                }

                var cards = await page.QuerySelectorAllAsync($"#div_{letter} .CardDetails");

                progress?.Report($"[{letter}] Found {cards.Count} card blocks");

                foreach (var card in cards)
                {
                    try
                    {
                        var data = await ExtractCardDataAsync(card, url);
                        if (data == null) continue;
                        scraped.Add(data);
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"Error extracting card: {ex.Message}");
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
            result.Errors.Add($"[{letter}] Fatal error: {ex.Message}");
            _logger.LogError(ex, "Error scraping letter {Letter}", letter);
            return result;
        }

        // Upsert into DB (outside browser scope to free browser resources first)
        var dbResult = await UpsertCardsAsync(scraped, progress);
        result.Added += dbResult.Added;
        result.Updated += dbResult.Updated;
        result.Skipped += dbResult.Skipped;
        result.Errors.AddRange(dbResult.Errors);
        result.Log.AddRange(dbResult.Log);

        return result;
    }

    private async Task<ScrapedCardData?> ExtractCardDataAsync(IElementHandle card, string sourceUrl)
    {
        // Bank name from static HTML
        var bankEl = await card.QuerySelectorAsync(".apply_now_bank_name");
        var bankRaw = bankEl != null ? (await bankEl.InnerTextAsync()).Trim() : string.Empty;

        if (!IsSupportedBank(bankRaw)) return null;

        // Card name (h2 inside .CardDetails, JS-populated)
        var nameEl = await card.QuerySelectorAsync("h2");
        var cardName = nameEl != null ? (await nameEl.InnerTextAsync()).Trim() : string.Empty;
        if (string.IsNullOrWhiteSpace(cardName) || cardName == "card_name") return null;

        // Description / reward text
        var descEl = await card.QuerySelectorAsync(".midDetail");
        if (descEl == null) descEl = await card.QuerySelectorAsync(".card-description");
        var description = descEl != null ? (await descEl.InnerTextAsync()).Trim() : null;

        // Card type from data-crd attribute on the block
        var cardType = await card.GetAttributeAsync("data-crd");

        // Review link for slug
        var linkEl = await card.QuerySelectorAsync("a[href*='/credit-card-review/']");
        var reviewUrl = linkEl != null ? await linkEl.GetAttributeAsync("href") : null;
        if (reviewUrl != null && !reviewUrl.StartsWith("http"))
            reviewUrl = "https://www.cardratings.com" + reviewUrl;

        var rewards = description != null ? _rewardParser.ParseRewards(description) : new List<ScrapedReward>();

        return new ScrapedCardData
        {
            CardName = cardName,
            BankName = NormalizeBankName(bankRaw),
            Description = description,
            ReviewUrl = reviewUrl ?? sourceUrl,
            CardType = cardType,
            Rewards = rewards
        };
    }

    private async Task<ScrapeResult> UpsertCardsAsync(List<ScrapedCardData> cards, IProgress<string>? progress)
    {
        var result = new ScrapeResult();
        await using var db = await _dbFactory.CreateDbContextAsync();

        foreach (var data in cards)
        {
            try
            {
                // Upsert Bank — handle concurrent insert race condition
                var bank = await db.Banks.FirstOrDefaultAsync(b => b.Name == data.BankName);
                if (bank == null)
                {
                    try
                    {
                        bank = new Bank { Name = data.BankName };
                        db.Banks.Add(bank);
                        await db.SaveChangesAsync();
                        result.Log.Add($"Added bank: {bank.Name}");
                    }
                    catch (DbUpdateException)
                    {
                        // Another concurrent request inserted the bank — fetch the existing one
                        db.ChangeTracker.Clear();
                        bank = await db.Banks.FirstOrDefaultAsync(b => b.Name == data.BankName);
                        if (bank == null)
                        {
                            result.Errors.Add($"Could not upsert bank '{data.BankName}'");
                            continue;
                        }
                    }
                }

                // Upsert CreditCard
                var card = await db.CreditCards
                    .Include(c => c.RewardCategories)
                    .FirstOrDefaultAsync(c => c.Name == data.CardName && c.BankId == bank.Id);

                bool isNew = card == null;
                if (isNew)
                {
                    card = new CreditCard { Name = data.CardName, BankId = bank.Id };
                    db.CreditCards.Add(card);
                }

                if (card == null)
                {
                    result.Errors.Add($"Failed to create card '{data.CardName}'");
                    continue;
                }

                card.Description = data.Description;
                await db.SaveChangesAsync();

                // Upsert RewardCategories — replace non-rotating ones from scrape
                if (data.Rewards.Any())
                {
                    // Remove old scraped (non-rotating) rewards for this card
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
                    result.Log.Add($"Added card: {data.CardName} ({data.BankName})");
                }
                else
                {
                    result.Updated++;
                    result.Log.Add($"Updated card: {data.CardName} ({data.BankName})");
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"DB error for '{data.CardName}': {ex.Message}");
            }
        }

        return result;
    }

    private bool IsSupportedBank(string bankName)
    {
        if (string.IsNullOrWhiteSpace(bankName)) return false;
        var lower = bankName.ToLowerInvariant();
        return SupportedBanks.Any(b => lower.Contains(b.ToLowerInvariant()));
    }

    private string NormalizeBankName(string bankName)
    {
        var lower = bankName.ToLowerInvariant();
        foreach (var (key, normalized) in BankNameNormalized)
        {
            if (lower.Contains(key.ToLowerInvariant()))
                return normalized;
        }
        return bankName;
    }
}
