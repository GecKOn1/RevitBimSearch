namespace RevitBimSearch.Models;

/// <summary>
/// Filters for narrowing BIM object search results.
/// </summary>
public class SearchFilter
{
    public string Query { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string FileFormat { get; set; } = "rfa";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    /// <summary>
    /// Pre-defined equipment categories for restaurant/catering.
    /// </summary>
    public static readonly List<string> CateringCategories = new()
    {
        "All Categories",
        "Ovens & Ranges",
        "Refrigeration",
        "Dishwashers",
        "Fryers",
        "Grills & Griddles",
        "Food Prep Tables",
        "Sinks & Plumbing",
        "Ventilation & Hoods",
        "Serving & Display",
        "Storage & Shelving",
        "Ice Machines",
        "Beverage Equipment",
        "Warming & Holding",
        "Mixers & Blenders",
        "Steam Equipment",
        "Countertops & Work Tables"
    };

    /// <summary>
    /// Supported BIM file formats.
    /// </summary>
    public static readonly List<string> SupportedFormats = new()
    {
        "rfa",
        "rvt",
        "ifc",
        "dwg"
    };
}
