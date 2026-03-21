using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using Autodesk.Revit.UI;
using RevitBimSearch.Models;
using RevitBimSearch.Services;
using RevitBimSearch.ViewModels;

namespace RevitBimSearch.UI;

/// <summary>
/// Main BIM Equipment Search window — code-behind.
/// </summary>
public partial class SearchWindow : Window
{
    private readonly SearchViewModel _viewModel;
    private readonly UIApplication? _uiApp;
    private readonly PluginSettings _settings;

    public SearchWindow(UIApplication? uiApp, BimSearchAggregator aggregator, PluginSettings settings)
    {
        InitializeComponent();

        _uiApp = uiApp;
        _settings = settings;

        var downloadService = new FileDownloadService(settings, aggregator);
        _viewModel = new SearchViewModel(aggregator, downloadService, settings);
        DataContext = _viewModel;

        SearchBox.Focus();
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.SearchAsync();
    }

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await _viewModel.SearchAsync();
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CancelSearch();
    }

    private async void DownloadButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: BimFileInfo file }) return;

        var filePath = await _viewModel.DownloadSelectedFileAsync(file);
        if (filePath != null)
        {
            MessageBox.Show(
                $"File downloaded to:\n{filePath}",
                "Download Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private async void LoadInRevitButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: BimFileInfo file }) return;

        // First download the file
        var filePath = await _viewModel.DownloadSelectedFileAsync(file);
        if (filePath == null) return;

        // Then load into Revit
        if (_uiApp == null)
        {
            MessageBox.Show(
                "Revit connection not available.\n" +
                "The file has been downloaded — you can load it manually via Insert > Load Family.",
                "Load Family",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        try
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (extension != ".rfa")
            {
                MessageBox.Show(
                    $"Only .rfa files can be loaded directly into Revit.\n" +
                    $"This file ({extension}) has been downloaded to:\n{filePath}",
                    "File Format",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            RevitFamilyLoader.LoadAndPlaceFamily(_uiApp, filePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error loading family: {ex.Message}\n\n" +
                $"The file has been downloaded to:\n{filePath}",
                "Load Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OpenUrlButton_Click(object sender, RoutedEventArgs e)
    {
        var url = _viewModel.SelectedResult?.ProductUrl;
        if (!string.IsNullOrEmpty(url))
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { }
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(_settings)
        {
            Owner = this
        };
        settingsWindow.ShowDialog();
    }
}
