using System.Windows;
using Microsoft.Win32;
using RevitBimSearch.Models;

namespace RevitBimSearch.UI;

/// <summary>
/// Settings window for configuring download paths, API credentials, and library paths.
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly PluginSettings _settings;

    public SettingsWindow(PluginSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        LoadSettings();
    }

    private void LoadSettings()
    {
        DownloadFolderBox.Text = _settings.DownloadFolder;
        AutoLoadCheckBox.IsChecked = _settings.AutoLoadAfterDownload;
        OrganizeByCategoryCheckBox.IsChecked = _settings.OrganizeByCategory;
        OrganizeByManufacturerCheckBox.IsChecked = _settings.OrganizeByManufacturer;
        ClientIdBox.Text = _settings.BimObjectClientId;
        ClientSecretBox.Password = _settings.BimObjectClientSecret;

        foreach (var item in FormatCombo.Items)
        {
            if (item is System.Windows.Controls.ComboBoxItem comboItem &&
                comboItem.Content?.ToString() == _settings.PreferredFormat)
            {
                FormatCombo.SelectedItem = comboItem;
                break;
            }
        }

        LibraryPathsList.Items.Clear();
        foreach (var path in _settings.CustomLibraryPaths)
        {
            LibraryPathsList.Items.Add(path);
        }
    }

    private void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select Download Folder"
        };

        if (dialog.ShowDialog() == true)
        {
            DownloadFolderBox.Text = dialog.FolderName;
        }
    }

    private void AddLibraryPath_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select Library Folder"
        };

        if (dialog.ShowDialog() == true)
        {
            if (!LibraryPathsList.Items.Contains(dialog.FolderName))
            {
                LibraryPathsList.Items.Add(dialog.FolderName);
            }
        }
    }

    private void RemoveLibraryPath_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryPathsList.SelectedItem != null)
        {
            LibraryPathsList.Items.Remove(LibraryPathsList.SelectedItem);
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.DownloadFolder = DownloadFolderBox.Text;
        _settings.AutoLoadAfterDownload = AutoLoadCheckBox.IsChecked ?? true;
        _settings.OrganizeByCategory = OrganizeByCategoryCheckBox.IsChecked ?? true;
        _settings.OrganizeByManufacturer = OrganizeByManufacturerCheckBox.IsChecked ?? false;
        _settings.BimObjectClientId = ClientIdBox.Text;
        _settings.BimObjectClientSecret = ClientSecretBox.Password;

        if (FormatCombo.SelectedItem is System.Windows.Controls.ComboBoxItem selectedFormat)
        {
            _settings.PreferredFormat = selectedFormat.Content?.ToString() ?? "rfa";
        }

        _settings.CustomLibraryPaths.Clear();
        foreach (var item in LibraryPathsList.Items)
        {
            _settings.CustomLibraryPaths.Add(item.ToString() ?? string.Empty);
        }

        _settings.Save();

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
