using RevitBimSearch.Models;

namespace RevitBimSearch.Services;

/// <summary>
/// Searches for BIM families in local Revit library folders on the user's machine.
/// </summary>
public class LocalSearchProvider : IBimSearchProvider
{
    private readonly List<string> _libraryPaths = new();

    public string ProviderName => "Local Library";
    public string ProviderDescription => "Search Revit family files (.rfa) in your local library folders";
    public bool RequiresAuthentication => false;
    public bool IsAuthenticated => true;

    public LocalSearchProvider() { }

    public LocalSearchProvider(IEnumerable<string> libraryPaths)
    {
        _libraryPaths.AddRange(libraryPaths);
    }

    public void AddLibraryPath(string path)
    {
        if (!_libraryPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
            _libraryPaths.Add(path);
    }

    public void SetLibraryPaths(IEnumerable<string> paths)
    {
        _libraryPaths.Clear();
        _libraryPaths.AddRange(paths);
    }

    public Task<List<BimSearchResult>> SearchAsync(SearchFilter filter, CancellationToken cancellationToken = default)
    {
        var results = new List<BimSearchResult>();

        // Add default Revit library paths if none configured
        var searchPaths = _libraryPaths.Count > 0
            ? _libraryPaths
            : GetDefaultRevitLibraryPaths();

        foreach (var basePath in searchPaths)
        {
            if (!Directory.Exists(basePath)) continue;

            var extensions = filter.FileFormat switch
            {
                "rfa" => new[] { "*.rfa" },
                "rvt" => new[] { "*.rvt" },
                "ifc" => new[] { "*.ifc" },
                "dwg" => new[] { "*.dwg" },
                _ => new[] { "*.rfa", "*.rvt", "*.ifc", "*.dwg" }
            };

            foreach (var ext in extensions)
            {
                try
                {
                    var files = Directory.EnumerateFiles(basePath, ext, SearchOption.AllDirectories);

                    foreach (var file in files)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var fileName = Path.GetFileNameWithoutExtension(file);

                        if (!string.IsNullOrEmpty(filter.Query) &&
                            !fileName.Contains(filter.Query, StringComparison.OrdinalIgnoreCase) &&
                            !file.Contains(filter.Query, StringComparison.OrdinalIgnoreCase))
                            continue;

                        var fileInfo = new FileInfo(file);
                        var category = GetCategoryFromPath(file, basePath);

                        if (!string.IsNullOrEmpty(filter.Category) &&
                            filter.Category != "All Categories" &&
                            !category.Contains(filter.Category, StringComparison.OrdinalIgnoreCase))
                            continue;

                        results.Add(new BimSearchResult
                        {
                            Id = file,
                            Name = fileName,
                            Description = $"Local file: {file}",
                            Category = category,
                            Manufacturer = "Local",
                            SourceProvider = ProviderName,
                            AvailableFiles = new List<BimFileInfo>
                            {
                                new()
                                {
                                    FileId = file,
                                    FileName = Path.GetFileName(file),
                                    Format = Path.GetExtension(file).TrimStart('.').ToLowerInvariant(),
                                    DownloadUrl = file,
                                    FileSizeBytes = fileInfo.Length
                                }
                            }
                        });
                    }
                }
                catch (UnauthorizedAccessException) { }
                catch (DirectoryNotFoundException) { }
            }
        }

        // Apply paging
        var paged = results
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToList();

        return Task.FromResult(paged);
    }

    public Task<BimSearchResult?> GetProductDetailsAsync(string productId, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(productId)) return Task.FromResult<BimSearchResult?>(null);

        var fileInfo = new FileInfo(productId);
        var result = new BimSearchResult
        {
            Id = productId,
            Name = Path.GetFileNameWithoutExtension(productId),
            Description = $"Local file: {productId}\nSize: {fileInfo.Length / 1024.0:F1} KB\nModified: {fileInfo.LastWriteTime}",
            Category = GetCategoryFromPath(productId, Path.GetDirectoryName(productId) ?? string.Empty),
            Manufacturer = "Local",
            SourceProvider = ProviderName,
            AvailableFiles = new List<BimFileInfo>
            {
                new()
                {
                    FileId = productId,
                    FileName = Path.GetFileName(productId),
                    Format = Path.GetExtension(productId).TrimStart('.').ToLowerInvariant(),
                    DownloadUrl = productId,
                    FileSizeBytes = fileInfo.Length
                }
            }
        };

        return Task.FromResult<BimSearchResult?>(result);
    }

    public Task<string> DownloadFileAsync(string productId, string fileId, string destinationFolder, CancellationToken cancellationToken = default)
    {
        // For local files, just copy to the destination
        var sourcePath = fileId;
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Local BIM file not found", sourcePath);

        Directory.CreateDirectory(destinationFolder);
        var destPath = Path.Combine(destinationFolder, Path.GetFileName(sourcePath));

        if (!string.Equals(sourcePath, destPath, StringComparison.OrdinalIgnoreCase))
            File.Copy(sourcePath, destPath, overwrite: true);

        return Task.FromResult(destPath);
    }

    private static string GetCategoryFromPath(string filePath, string basePath)
    {
        var relativePath = Path.GetRelativePath(basePath, filePath);
        var parts = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Length > 1 ? parts[0] : "Uncategorized";
    }

    private static List<string> GetDefaultRevitLibraryPaths()
    {
        var paths = new List<string>();

        // Standard Revit family library locations
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        var userDocs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        // Revit 2025/2026 default library paths
        for (var year = 2024; year <= 2027; year++)
        {
            paths.Add(Path.Combine(programData, "Autodesk", $"RVT {year}", "Libraries"));
            paths.Add(Path.Combine(programData, "Autodesk", $"Revit {year}", "Libraries"));
            paths.Add(Path.Combine(userDocs, "Autodesk", $"Revit {year}"));
        }

        // RevitBimSearch download folder
        paths.Add(Path.Combine(userDocs, "RevitBimSearch", "Downloads"));

        return paths;
    }
}
