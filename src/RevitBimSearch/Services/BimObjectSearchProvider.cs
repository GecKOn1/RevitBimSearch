using System.Net.Http;
using System.Net.Http.Headers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RevitBimSearch.Models;

namespace RevitBimSearch.Services;

/// <summary>
/// Search provider that integrates with the BIMobject Search API.
/// Requires OAuth2 credentials from https://developer.bimobject.com
/// </summary>
public class BimObjectSearchProvider : IBimSearchProvider
{
    private readonly HttpClient _httpClient;
    private string _accessToken = string.Empty;
    private DateTime _tokenExpiry = DateTime.MinValue;

    private const string AuthBaseUrl = "https://accounts.bimobject.com";
    private const string SearchBaseUrl = "https://api.bimobject.com/search/v2";
    private const string DownloadBaseUrl = "https://api.bimobject.com/download/v1";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;

    public string ProviderName => "BIMobject";
    public string ProviderDescription => "Search millions of BIM objects from BIMobject.com — the world's largest BIM content platform";
    public bool RequiresAuthentication => true;
    public bool IsAuthenticated => !string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _tokenExpiry;

    public BimObjectSearchProvider()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public BimObjectSearchProvider(string clientId, string clientSecret) : this()
    {
        ClientId = clientId;
        ClientSecret = clientSecret;
    }

    private async Task EnsureAuthenticatedAsync(CancellationToken cancellationToken)
    {
        if (IsAuthenticated) return;

        if (string.IsNullOrEmpty(ClientId) || string.IsNullOrEmpty(ClientSecret))
            throw new InvalidOperationException(
                "BIMobject API credentials not configured. " +
                "Register at https://developer.bimobject.com to get a Client ID and Secret, " +
                "then enter them in Settings.");

        var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = ClientId,
            ["client_secret"] = ClientSecret,
            ["scope"] = "search download"
        });

        var response = await _httpClient.PostAsync(
            $"{AuthBaseUrl}/identity/connect/token",
            tokenRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var tokenData = JObject.Parse(json);

        _accessToken = tokenData["access_token"]?.ToString() ?? string.Empty;
        var expiresIn = tokenData["expires_in"]?.Value<int>() ?? 3600;
        _tokenExpiry = DateTime.UtcNow.AddSeconds(expiresIn - 60);

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _accessToken);
    }

    public async Task<List<BimSearchResult>> SearchAsync(SearchFilter filter, CancellationToken cancellationToken = default)
    {
        await EnsureAuthenticatedAsync(cancellationToken);

        var queryParams = new List<string>
        {
            $"text={Uri.EscapeDataString(filter.Query)}",
            $"page={filter.Page}",
            $"count={filter.PageSize}"
        };

        if (!string.IsNullOrEmpty(filter.Category) && filter.Category != "All Categories")
        {
            queryParams.Add($"category={Uri.EscapeDataString(filter.Category)}");
        }

        var url = $"{SearchBaseUrl}/products?{string.Join("&", queryParams)}";
        var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var data = JObject.Parse(json);

        var results = new List<BimSearchResult>();
        var products = data["data"] as JArray ?? new JArray();

        foreach (var product in products)
        {
            var result = new BimSearchResult
            {
                Id = product["id"]?.ToString() ?? string.Empty,
                Name = product["name"]?.ToString() ?? string.Empty,
                Description = product["description"]?.ToString() ?? string.Empty,
                Manufacturer = product["brand"]?["name"]?.ToString() ?? string.Empty,
                Category = product["category"]?["name"]?.ToString() ?? string.Empty,
                ThumbnailUrl = product["imageUrl"]?.ToString() ?? string.Empty,
                SourceProvider = ProviderName,
                ProductUrl = $"https://www.bimobject.com/product/{product["id"]}"
            };

            var files = product["files"] as JArray;
            if (files != null)
            {
                foreach (var file in files)
                {
                    var format = file["format"]?.ToString()?.ToLowerInvariant() ?? string.Empty;
                    if (SearchFilter.SupportedFormats.Contains(format))
                    {
                        result.AvailableFiles.Add(new BimFileInfo
                        {
                            FileId = file["id"]?.ToString() ?? string.Empty,
                            FileName = file["name"]?.ToString() ?? string.Empty,
                            Format = format,
                            DownloadUrl = file["downloadUrl"]?.ToString() ?? string.Empty,
                            FileSizeBytes = file["size"]?.Value<long>() ?? 0
                        });
                    }
                }
            }

            results.Add(result);
        }

        return results;
    }

    public async Task<BimSearchResult?> GetProductDetailsAsync(string productId, CancellationToken cancellationToken = default)
    {
        await EnsureAuthenticatedAsync(cancellationToken);

        var url = $"{SearchBaseUrl}/products/{productId}";
        var response = await _httpClient.GetAsync(url, cancellationToken);

        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var product = JObject.Parse(json);

        var result = new BimSearchResult
        {
            Id = product["id"]?.ToString() ?? string.Empty,
            Name = product["name"]?.ToString() ?? string.Empty,
            Description = product["description"]?.ToString() ?? string.Empty,
            Manufacturer = product["brand"]?["name"]?.ToString() ?? string.Empty,
            Category = product["category"]?["name"]?.ToString() ?? string.Empty,
            ThumbnailUrl = product["imageUrl"]?.ToString() ?? string.Empty,
            SourceProvider = ProviderName,
            ProductUrl = $"https://www.bimobject.com/product/{productId}"
        };

        var files = product["files"] as JArray;
        if (files != null)
        {
            foreach (var file in files)
            {
                result.AvailableFiles.Add(new BimFileInfo
                {
                    FileId = file["id"]?.ToString() ?? string.Empty,
                    FileName = file["name"]?.ToString() ?? string.Empty,
                    Format = file["format"]?.ToString()?.ToLowerInvariant() ?? string.Empty,
                    DownloadUrl = file["downloadUrl"]?.ToString() ?? string.Empty,
                    FileSizeBytes = file["size"]?.Value<long>() ?? 0
                });
            }
        }

        return result;
    }

    public async Task<string> DownloadFileAsync(string productId, string fileId, string destinationFolder, CancellationToken cancellationToken = default)
    {
        await EnsureAuthenticatedAsync(cancellationToken);

        var url = $"{DownloadBaseUrl}/products/{productId}/files/{fileId}";
        var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var contentDisposition = response.Content.Headers.ContentDisposition;
        var fileName = contentDisposition?.FileName?.Trim('"') ?? $"{productId}_{fileId}.rfa";

        Directory.CreateDirectory(destinationFolder);
        var filePath = Path.Combine(destinationFolder, fileName);

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        await File.WriteAllBytesAsync(filePath, bytes, cancellationToken);

        return filePath;
    }
}
