using Newtonsoft.Json;

namespace RevitBimSearch.Models;

/// <summary>
/// Persistent settings for the BIM Search plugin.
/// </summary>
public class PluginSettings
{
    public string DownloadFolder { get; set; } = string.Empty;
    public string BimObjectClientId { get; set; } = string.Empty;
    public string BimObjectClientSecret { get; set; } = string.Empty;
    public bool AutoLoadAfterDownload { get; set; } = true;
    public bool OrganizeByCategory { get; set; } = true;
    public bool OrganizeByManufacturer { get; set; }
    public string PreferredFormat { get; set; } = "rfa";
    public List<string> CustomLibraryPaths { get; set; } = new();
    public List<string> SearchHistory { get; set; } = new();
    public int MaxSearchHistoryItems { get; set; } = 50;

    private static string SettingsFilePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RevitBimSearch",
            "settings.json");

    public static PluginSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                return JsonConvert.DeserializeObject<PluginSettings>(json) ?? new PluginSettings();
            }
        }
        catch
        {
            // Fall through to default
        }

        var settings = new PluginSettings();
        settings.InitializeDefaults();
        return settings;
    }

    public void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsFilePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var json = JsonConvert.SerializeObject(this, Formatting.Indented);
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
            // Silently fail — settings are not critical
        }
    }

    public void AddSearchHistory(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return;

        SearchHistory.Remove(query);
        SearchHistory.Insert(0, query);

        if (SearchHistory.Count > MaxSearchHistoryItems)
            SearchHistory.RemoveRange(MaxSearchHistoryItems, SearchHistory.Count - MaxSearchHistoryItems);

        Save();
    }

    private void InitializeDefaults()
    {
        if (string.IsNullOrEmpty(DownloadFolder))
        {
            DownloadFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "RevitBimSearch",
                "Downloads");
        }
    }
}
