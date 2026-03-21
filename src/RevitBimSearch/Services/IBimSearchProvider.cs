using RevitBimSearch.Models;

namespace RevitBimSearch.Services;

/// <summary>
/// Interface for BIM object search providers.
/// Each provider searches a different source (BIMobject, ARCAT, local files, etc.)
/// </summary>
public interface IBimSearchProvider
{
    string ProviderName { get; }
    string ProviderDescription { get; }
    bool RequiresAuthentication { get; }
    bool IsAuthenticated { get; }

    Task<List<BimSearchResult>> SearchAsync(SearchFilter filter, CancellationToken cancellationToken = default);
    Task<BimSearchResult?> GetProductDetailsAsync(string productId, CancellationToken cancellationToken = default);
    Task<string> DownloadFileAsync(string productId, string fileId, string destinationFolder, CancellationToken cancellationToken = default);
}
