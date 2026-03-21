using System.Reflection;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;

namespace RevitBimSearch;

/// <summary>
/// Revit External Application — creates the ribbon tab, panel, and button.
/// This is the entry point for the plugin when Revit starts.
/// </summary>
public class App : IExternalApplication
{
    public static readonly string TabName = "BIM Search";
    public static readonly string PanelName = "Kitchen & Catering";

    public Result OnStartup(UIControlledApplication application)
    {
        try
        {
            // Create a custom ribbon tab
            application.CreateRibbonTab(TabName);
        }
        catch
        {
            // Tab might already exist
        }

        // Create ribbon panel
        var panel = application.CreateRibbonPanel(TabName, PanelName);

        // Create the search button
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var searchButtonData = new PushButtonData(
            "BimSearchCommand",
            "Search\nBIM Equipment",
            assemblyPath,
            "RevitBimSearch.Commands.SearchBimCommand")
        {
            ToolTip = "Search for kitchen and catering BIM equipment from online libraries and local files",
            LongDescription =
                "Opens the BIM Equipment Search window where you can:\n" +
                "• Search BIMobject for millions of BIM objects\n" +
                "• Browse local Revit family libraries\n" +
                "• Filter by category (ovens, fridges, sinks, etc.)\n" +
                "• Download .rfa files and load them directly into your project"
        };

        // Try to load icons
        try
        {
            var iconUri32 = GetResourceUri("Resources/icon32.png");
            var iconUri16 = GetResourceUri("Resources/icon16.png");

            if (iconUri32 != null)
                searchButtonData.LargeImage = new BitmapImage(iconUri32);
            if (iconUri16 != null)
                searchButtonData.Image = new BitmapImage(iconUri16);
        }
        catch
        {
            // Icons are optional — button works without them
        }

        panel.AddItem(searchButtonData);

        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application)
    {
        return Result.Succeeded;
    }

    private static Uri? GetResourceUri(string relativePath)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var assemblyName = assembly.GetName().Name;
        var uri = new Uri($"pack://application:,,,/{assemblyName};component/{relativePath}", UriKind.Absolute);
        return uri;
    }
}
