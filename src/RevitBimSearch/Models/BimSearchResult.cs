namespace RevitBimSearch.Models;

/// <summary>
/// Represents a single BIM object search result from any provider.
/// </summary>
public class BimSearchResult
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public string SourceProvider { get; set; } = string.Empty;
    public string ProductUrl { get; set; } = string.Empty;
    public List<BimFileInfo> AvailableFiles { get; set; } = new();
}

/// <summary>
/// Represents a downloadable BIM file associated with a search result.
/// </summary>
public class BimFileInfo
{
    public string FileId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }

    public string FileSizeDisplay =>
        FileSizeBytes switch
        {
            < 1024 => $"{FileSizeBytes} B",
            < 1024 * 1024 => $"{FileSizeBytes / 1024.0:F1} KB",
            _ => $"{FileSizeBytes / (1024.0 * 1024.0):F1} MB"
        };
}
