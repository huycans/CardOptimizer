namespace CardOptimizer.Services;

public interface ISpecializedCardScraperService
{
    string CardName { get; }
    Task<ScrapeResult> ScrapeAsync(IProgress<string>? progress = null);
}
