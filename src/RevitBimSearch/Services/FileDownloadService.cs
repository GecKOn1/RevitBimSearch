using RevitBimSearch.Models;

namespace RevitBimSearch.Services;

/// <summary>
/// Manages downloading BIM files and organizing them into the local library structure.
/// </summary>
public class FileDownloadService
{
    private readonly PluginSettings _settings;
    private readonly BimSearchAggregator _aggregator;

    public FileDownloadService(PluginSettings settings, BimSearchAggregator aggregator)
    {
        _settings = settings;
        _aggregator = aggregator;
    }

    /// <summary>
    /// Downloads a BIM file and organizes it according to user preferences.
    /// Returns the final file path.
    /// </summary>
    public async Task<string> DownloadAndOrganizeAsync(
        BimSearchResult product,
        BimFileInfo file,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var destinationFolder = BuildDestinationPath(product);
        Directory.CreateDirectory(destinationFolder);

        progress?.Report(10);

        var filePath = await _aggregator.DownloadFileAsync(
            product.SourceProvider,
            product.Id,
            file.FileId,
            destinationFolder,
            cancellationToken);

        progress?.Report(90);

        // Rename file to a clean name if needed
        var cleanName = SanitizeFileName(product.Name);
        var extension = Path.GetExtension(filePath);
        var cleanPath = Path.Combine(
            Path.GetDirectoryName(filePath) ?? destinationFolder,
            $"{cleanName}{extension}");

        if (!string.Equals(filePath, cleanPath, StringComparison.OrdinalIgnoreCase) &&
            !File.Exists(cleanPath))
        {
            File.Move(filePath, cleanPath);
            filePath = cleanPath;
        }

        progress?.Report(100);

        return filePath;
    }

    /// <summary>
    /// Builds the destination folder path based on organization settings.
    /// </summary>
    private string BuildDestinationPath(BimSearchResult product)
    {
        var basePath = _settings.DownloadFolder;

        if (string.IsNullOrEmpty(basePath))
        {
            basePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "RevitBimSearch",
                "Downloads");
        }

        if (_settings.OrganizeByCategory && !string.IsNullOrEmpty(product.Category))
        {
            basePath = Path.Combine(basePath, SanitizeFileName(product.Category));
        }

        if (_settings.OrganizeByManufacturer && !string.IsNullOrEmpty(product.Manufacturer))
        {
            basePath = Path.Combine(basePath, SanitizeFileName(product.Manufacturer));
        }

        return basePath;
    }

    /// <summary>
    /// Gets a list of all downloaded BIM files organized by category.
    /// </summary>
    public Dictionary<string, List<string>> GetDownloadedFiles()
    {
        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(_settings.DownloadFolder))
            return result;

        var extensions = new[] { "*.rfa", "*.rvt", "*.ifc", "*.dwg" };

        foreach (var ext in extensions)
        {
            foreach (var file in Directory.EnumerateFiles(_settings.DownloadFolder, ext, SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(_settings.DownloadFolder, file);
                var parts = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var category = parts.Length > 1 ? parts[0] : "Uncategorized";

                if (!result.ContainsKey(category))
                    result[category] = new List<string>();

                result[category].Add(file);
            }
        }

        return result;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return sanitized.Trim().TrimEnd('.');
    }
}
