using RevitBimSearch.Models;

namespace RevitBimSearch.Services;

/// <summary>
/// Aggregates search results from multiple BIM search providers.
/// </summary>
public class BimSearchAggregator
{
    private readonly List<IBimSearchProvider> _providers = new();

    public IReadOnlyList<IBimSearchProvider> Providers => _providers.AsReadOnly();

    public void RegisterProvider(IBimSearchProvider provider)
    {
        _providers.Add(provider);
    }

    public void RemoveProvider(string providerName)
    {
        _providers.RemoveAll(p => p.ProviderName == providerName);
    }

    /// <summary>
    /// Search across all registered providers concurrently.
    /// </summary>
    public async Task<List<BimSearchResult>> SearchAllAsync(
        SearchFilter filter,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var allResults = new List<BimSearchResult>();
        var tasks = new List<Task<(string Provider, List<BimSearchResult> Results, string? Error)>>();

        foreach (var provider in _providers)
        {
            var p = provider;
            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    progress?.Report($"Searching {p.ProviderName}...");
                    var results = await p.SearchAsync(filter, cancellationToken);
                    return (p.ProviderName, results, (string?)null);
                }
                catch (Exception ex)
                {
                    return (p.ProviderName, new List<BimSearchResult>(), (string?)ex.Message);
                }
            }, cancellationToken));
        }

        var completedTasks = await Task.WhenAll(tasks);

        foreach (var (provider, results, error) in completedTasks)
        {
            if (error != null)
            {
                progress?.Report($"⚠ {provider}: {error}");
            }
            else
            {
                progress?.Report($"✓ {provider}: {results.Count} results");
                allResults.AddRange(results);
            }
        }

        return allResults;
    }

    /// <summary>
    /// Search a specific provider only.
    /// </summary>
    public async Task<List<BimSearchResult>> SearchProviderAsync(
        string providerName,
        SearchFilter filter,
        CancellationToken cancellationToken = default)
    {
        var provider = _providers.FirstOrDefault(p => p.ProviderName == providerName);
        if (provider == null)
            throw new ArgumentException($"Provider '{providerName}' not found");

        return await provider.SearchAsync(filter, cancellationToken);
    }

    /// <summary>
    /// Download a file using the appropriate provider.
    /// </summary>
    public async Task<string> DownloadFileAsync(
        string providerName,
        string productId,
        string fileId,
        string destinationFolder,
        CancellationToken cancellationToken = default)
    {
        var provider = _providers.FirstOrDefault(p => p.ProviderName == providerName)
            ?? throw new ArgumentException($"Provider '{providerName}' not found");

        return await provider.DownloadFileAsync(productId, fileId, destinationFolder, cancellationToken);
    }
}
