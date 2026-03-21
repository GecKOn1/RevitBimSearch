# RevitBimSearch — Kitchen & Catering BIM Equipment Finder

A Revit add-in plugin for kitchen designers to **search, download, and import BIM files** (`.rfa` Revit families) of restaurant and catering equipment directly into Revit.

![Revit 2025+](https://img.shields.io/badge/Revit-2025%2B-blue)
![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)
![License](https://img.shields.io/badge/license-MIT-green)

---

## Features

- **Multi-source BIM search** — Search across BIMobject (world's largest BIM library) and your local Revit family folders simultaneously
- **Kitchen & catering focus** — Pre-configured categories: ovens, refrigeration, fryers, sinks, ventilation hoods, serving equipment, and more
- **One-click import** — Download `.rfa` files and load them directly into your active Revit project
- **Library management** — Downloads are automatically organized by category and/or manufacturer
- **Local library search** — Also searches your existing local Revit family folders for already-downloaded content
- **Settings & history** — Remembers your search history, preferred format, and library paths
- **Clean WPF interface** — Modern, responsive UI that integrates into Revit's ribbon

---

## Requirements

- **Revit 2025** or later (uses .NET 8)
- **Windows 10/11**
- **Visual Studio 2022** (for building)
- **.NET 8 SDK** installed

---

## Installation

### 1. Build the Plugin

```bash
# Clone the repo
git clone https://github.com/GecKOn1/RevitBimSearch.git
cd RevitBimSearch

# Build with Visual Studio or dotnet CLI
dotnet build src/RevitBimSearch/RevitBimSearch.csproj -c Release
```

> **Note:** The project references `RevitAPI.dll` and `RevitAPIUI.dll` from Revit's installation folder.
> If your Revit installation is in a non-default location, update the `<HintPath>` entries in the `.csproj` file.

### 2. Install the Add-in

1. **Copy the built DLL** and its dependencies from `src/RevitBimSearch/bin/Release/` to a folder, e.g.:
   ```
   C:\RevitBimSearch\
   ```

2. **Copy the `.addin` manifest** to Revit's add-in folder:
   ```
   Copy: addins/RevitBimSearch.addin
   To:   %APPDATA%\Autodesk\Revit\Addins\2025\
   ```

3. **Edit the `.addin` file** — update the `<Assembly>` path to point to your DLL:
   ```xml
   <Assembly>C:\RevitBimSearch\RevitBimSearch.dll</Assembly>
   ```

4. **Restart Revit** — you'll see a new **"BIM Search"** tab in the ribbon.

---

## Usage

### Searching for Equipment

1. Click **"Search BIM Equipment"** on the BIM Search ribbon tab
2. Type a search term (e.g., "commercial oven", "stainless steel sink", "walk-in cooler")
3. Optionally filter by:
   - **Category** — Ovens & Ranges, Refrigeration, Dishwashers, etc.
   - **Source** — BIMobject, Local Library, or All
   - **Format** — `.rfa`, `.rvt`, `.ifc`, `.dwg`
4. Click a result to see details and available files
5. Click **"Download"** to save the file, or **"Load in Revit"** to download and import in one step

### Configuring Settings

Click **Settings** in the header to configure:

- **Download folder** — where BIM files are saved (default: `Documents/RevitBimSearch/Downloads`)
- **Organization** — auto-sort by category, manufacturer, or both
- **BIMobject API credentials** — enter your Client ID & Secret from [developer.bimobject.com](https://developer.bimobject.com)
- **Custom library paths** — add your existing local Revit family folders to search

---

## Setting up BIMobject API Access

To search the BIMobject library (millions of free BIM objects), you need API credentials:

1. Go to [developer.bimobject.com](https://developer.bimobject.com)
2. Create a free developer account
3. Create a new App to get your **Client ID** and **Client Secret**
4. Enter these credentials in the plugin's Settings window

> The plugin works without BIMobject credentials — it will still search your local library folders.

---

## Project Structure

```
RevitBimSearch/
├── RevitBimSearch.sln              # Visual Studio solution
├── addins/
│   └── RevitBimSearch.addin        # Revit add-in manifest
├── src/RevitBimSearch/
│   ├── RevitBimSearch.csproj       # Project file (.NET 8, WPF)
│   ├── App.cs                      # IExternalApplication — ribbon setup
│   ├── Commands/
│   │   └── SearchBimCommand.cs     # IExternalCommand — opens search window
│   ├── Models/
│   │   ├── BimSearchResult.cs      # Search result data model
│   │   ├── SearchFilter.cs         # Filter/category definitions
│   │   └── PluginSettings.cs       # Persistent settings
│   ├── Services/
│   │   ├── IBimSearchProvider.cs   # Search provider interface
│   │   ├── BimObjectSearchProvider.cs  # BIMobject API integration
│   │   ├── LocalSearchProvider.cs  # Local file system search
│   │   ├── BimSearchAggregator.cs  # Multi-provider aggregator
│   │   ├── FileDownloadService.cs  # Download & organize files
│   │   └── RevitFamilyLoader.cs    # Load .rfa into Revit
│   ├── ViewModels/
│   │   └── SearchViewModel.cs      # MVVM ViewModel
│   └── UI/
│       ├── SearchWindow.xaml/.cs    # Main search window
│       ├── SettingsWindow.xaml/.cs  # Settings dialog
│       └── Converters/             # WPF value converters
└── README.md
```

---

## Adding More Search Providers

The plugin uses a provider pattern. To add a new BIM source:

1. Create a new class implementing `IBimSearchProvider`
2. Implement `SearchAsync`, `GetProductDetailsAsync`, and `DownloadFileAsync`
3. Register it in `SearchBimCommand.Execute`:
   ```csharp
   aggregator.RegisterProvider(new MyCustomProvider());
   ```

---

## Supported Equipment Categories

- Ovens & Ranges
- Refrigeration
- Dishwashers
- Fryers
- Grills & Griddles
- Food Prep Tables
- Sinks & Plumbing
- Ventilation & Hoods
- Serving & Display
- Storage & Shelving
- Ice Machines
- Beverage Equipment
- Warming & Holding
- Mixers & Blenders
- Steam Equipment
- Countertops & Work Tables

---

## License

MIT License — see [LICENSE](LICENSE) for details.
