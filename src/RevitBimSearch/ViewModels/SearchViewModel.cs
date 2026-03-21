using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using RevitBimSearch.Models;
using RevitBimSearch.Services;

namespace RevitBimSearch.ViewModels;

/// <summary>
/// ViewModel for the main BIM Search window. Implements MVVM pattern.
/// </summary>
public class SearchViewModel : INotifyPropertyChanged
{
    private readonly BimSearchAggregator _aggregator;
    private readonly FileDownloadService _downloadService;
    private readonly PluginSettings _settings;
    private CancellationTokenSource? _searchCts;

    public SearchViewModel(BimSearchAggregator aggregator, FileDownloadService downloadService, PluginSettings settings)
    {
        _aggregator = aggregator;
        _downloadService = downloadService;
        _settings = settings;

        Categories = new ObservableCollection<string>(SearchFilter.CateringCategories);
        SearchResults = new ObservableCollection<BimSearchResult>();
        ProviderNames = new ObservableCollection<string>(new[] { "All Providers" }.Concat(_aggregator.Providers.Select(p => p.ProviderName)));
        SearchHistory = new ObservableCollection<string>(_settings.SearchHistory);

        SelectedCategory = "All Categories";
        SelectedProvider = "All Providers";
        SelectedFormat = "rfa";
    }

    // --- Properties ---

    private string _searchQuery = string.Empty;
    public string SearchQuery
    {
        get => _searchQuery;
        set => SetField(ref _searchQuery, value);
    }

    private string _selectedCategory = "All Categories";
    public string SelectedCategory
    {
        get => _selectedCategory;
        set => SetField(ref _selectedCategory, value);
    }

    private string _selectedProvider = "All Providers";
    public string SelectedProvider
    {
        get => _selectedProvider;
        set => SetField(ref _selectedProvider, value);
    }

    private string _selectedFormat = "rfa";
    public string SelectedFormat
    {
        get => _selectedFormat;
        set => SetField(ref _selectedFormat, value);
    }

    private BimSearchResult? _selectedResult;
    public BimSearchResult? SelectedResult
    {
        get => _selectedResult;
        set => SetField(ref _selectedResult, value);
    }

    private bool _isSearching;
    public bool IsSearching
    {
        get => _isSearching;
        set => SetField(ref _isSearching, value);
    }

    private bool _isDownloading;
    public bool IsDownloading
    {
        get => _isDownloading;
        set => SetField(ref _isDownloading, value);
    }

    private string _statusMessage = "Ready — Search for kitchen and catering BIM equipment";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    private int _downloadProgress;
    public int DownloadProgress
    {
        get => _downloadProgress;
        set => SetField(ref _downloadProgress, value);
    }

    private int _totalResults;
    public int TotalResults
    {
        get => _totalResults;
        set => SetField(ref _totalResults, value);
    }

    public ObservableCollection<string> Categories { get; }
    public ObservableCollection<BimSearchResult> SearchResults { get; }
    public ObservableCollection<string> ProviderNames { get; }
    public ObservableCollection<string> SearchHistory { get; }

    // --- Commands ---

    public async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            StatusMessage = "Please enter a search term";
            return;
        }

        // Cancel any previous search
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var ct = _searchCts.Token;

        IsSearching = true;
        SearchResults.Clear();
        StatusMessage = "Searching...";

        try
        {
            var filter = new SearchFilter
            {
                Query = SearchQuery,
                Category = SelectedCategory,
                FileFormat = SelectedFormat,
                PageSize = 50
            };

            List<BimSearchResult> results;
            var progress = new Progress<string>(msg => StatusMessage = msg);

            if (SelectedProvider == "All Providers")
            {
                results = await _aggregator.SearchAllAsync(filter, progress, ct);
            }
            else
            {
                results = await _aggregator.SearchProviderAsync(SelectedProvider, filter, ct);
            }

            foreach (var result in results)
            {
                ct.ThrowIfCancellationRequested();
                SearchResults.Add(result);
            }

            TotalResults = SearchResults.Count;
            StatusMessage = $"Found {TotalResults} results for '{SearchQuery}'";

            _settings.AddSearchHistory(SearchQuery);
            if (!SearchHistory.Contains(SearchQuery))
                SearchHistory.Insert(0, SearchQuery);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Search cancelled";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Search error: {ex.Message}";
        }
        finally
        {
            IsSearching = false;
        }
    }

    public void CancelSearch()
    {
        _searchCts?.Cancel();
    }

    public async Task<string?> DownloadSelectedFileAsync(BimFileInfo file)
    {
        if (SelectedResult == null || file == null) return null;

        IsDownloading = true;
        DownloadProgress = 0;
        StatusMessage = $"Downloading {file.FileName}...";

        try
        {
            var progress = new Progress<int>(p =>
            {
                DownloadProgress = p;
                StatusMessage = $"Downloading {file.FileName}... {p}%";
            });

            var filePath = await _downloadService.DownloadAndOrganizeAsync(
                SelectedResult, file, progress);

            StatusMessage = $"Downloaded: {Path.GetFileName(filePath)}";
            return filePath;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Download error: {ex.Message}";
            return null;
        }
        finally
        {
            IsDownloading = false;
            DownloadProgress = 0;
        }
    }

    // --- INotifyPropertyChanged ---

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
