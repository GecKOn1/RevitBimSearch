using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitBimSearch.Models;
using RevitBimSearch.Services;
using RevitBimSearch.UI;

namespace RevitBimSearch.Commands;

/// <summary>
/// External command that opens the BIM Equipment Search window.
/// Triggered from the ribbon button.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class SearchBimCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        try
        {
            var uiApp = commandData.Application;

            // Load settings
            var settings = PluginSettings.Load();

            // Set up search providers
            var aggregator = new BimSearchAggregator();

            // Register BIMobject provider if credentials are configured
            if (!string.IsNullOrEmpty(settings.BimObjectClientId))
            {
                var bimObjectProvider = new BimObjectSearchProvider(
                    settings.BimObjectClientId,
                    settings.BimObjectClientSecret);
                aggregator.RegisterProvider(bimObjectProvider);
            }

            // Register local search provider
            var localProvider = new LocalSearchProvider(settings.CustomLibraryPaths);
            aggregator.RegisterProvider(localProvider);

            // Open the search window
            var window = new SearchWindow(uiApp, aggregator, settings);
            window.ShowDialog();

            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            TaskDialog.Show("BIM Search Error",
                $"An error occurred:\n{ex.Message}\n\n" +
                "Please check your settings and try again.");
            return Result.Failed;
        }
    }
}
