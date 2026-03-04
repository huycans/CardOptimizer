namespace CardOptimizer.Services;

public record IssuerInfo(string Name, string Url);

public interface IIssuerCardScraperService
{
    IReadOnlyList<IssuerInfo> Issuers { get; }
    Task<ScrapeResult> ScrapeIssuerAsync(string issuerName, IProgress<string>? progress = null);
    Task<ScrapeResult> ScrapeAllIssuersAsync(IProgress<string>? progress = null);
}
