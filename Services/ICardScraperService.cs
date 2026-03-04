namespace CardOptimizer.Services;

public class ScrapedCardData
{
    public string CardName { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ReviewUrl { get; set; }
    public string? CardType { get; set; }
    public List<ScrapedReward> Rewards { get; set; } = new();
}

public class ScrapedReward
{
    public string Category { get; set; } = string.Empty;
    public decimal Multiplier { get; set; }
    public string? MerchantName { get; set; }
}

public class ScrapeResult
{
    public int Added { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Log { get; set; } = new();
}

public interface ICardScraperService
{
    IReadOnlySet<char> AllowedLetters { get; }
    Task<ScrapeResult> ScrapeLetterAsync(char letter, IProgress<string>? progress = null);
    Task<ScrapeResult> ScrapeAllAsync(IProgress<string>? progress = null);
}
