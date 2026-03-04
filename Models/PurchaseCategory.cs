namespace CardOptimizer.Models;

public enum PurchaseCategory
{
    Gas,
    Grocery,
    Dining,
    Flight,        // was Travel (int=3, no DB corruption)
    Entertainment,
    Drugstores,
    Streaming,
    HomeImprovement,
    General,
    Hotel          // new, appended at end (int=9)
}
