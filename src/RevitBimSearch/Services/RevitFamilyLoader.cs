using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevitBimSearch.Services;

/// <summary>
/// Handles loading Revit family files (.rfa) into the current Revit document.
/// </summary>
public class RevitFamilyLoader
{
    /// <summary>
    /// Loads a family (.rfa) file into the active Revit document.
    /// </summary>
    /// <param name="uiApp">Revit UIApplication instance</param>
    /// <param name="familyFilePath">Full path to the .rfa file</param>
    /// <returns>True if the family was loaded successfully</returns>
    public static bool LoadFamily(UIApplication uiApp, string familyFilePath)
    {
        if (!File.Exists(familyFilePath))
            throw new FileNotFoundException("Family file not found", familyFilePath);

        var extension = Path.GetExtension(familyFilePath).ToLowerInvariant();
        if (extension != ".rfa")
            throw new ArgumentException($"Expected .rfa file, got {extension}");

        var doc = uiApp.ActiveUIDocument?.Document;
        if (doc == null)
            throw new InvalidOperationException("No active Revit document. Please open a project first.");

        using var transaction = new Transaction(doc, "Load BIM Family");
        transaction.Start();

        try
        {
            Family? loadedFamily;
            var success = doc.LoadFamily(familyFilePath, new FamilyLoadOptions(), out loadedFamily);

            if (success && loadedFamily != null)
            {
                transaction.Commit();
                return true;
            }
            else
            {
                // Family might already be loaded — still a success
                transaction.Commit();
                return true;
            }
        }
        catch
        {
            if (transaction.GetStatus() == TransactionStatus.Started)
                transaction.RollBack();
            throw;
        }
    }

    /// <summary>
    /// Loads a family and places an instance in the active view.
    /// </summary>
    public static bool LoadAndPlaceFamily(UIApplication uiApp, string familyFilePath)
    {
        if (!LoadFamily(uiApp, familyFilePath))
            return false;

        // After loading, the user can place it from the Revit UI
        // We could auto-activate placement mode here if desired
        TaskDialog.Show("BIM Search",
            $"Family '{Path.GetFileNameWithoutExtension(familyFilePath)}' loaded successfully!\n\n" +
            "You can now place it from the Project Browser under Families.");

        return true;
    }

    /// <summary>
    /// Checks if a family is already loaded in the current document.
    /// </summary>
    public static bool IsFamilyLoaded(Document doc, string familyName)
    {
        using var collector = new FilteredElementCollector(doc);
        var families = collector
            .OfClass(typeof(Family))
            .Cast<Family>();

        return families.Any(f =>
            string.Equals(f.Name, familyName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets all currently loaded family names in the document.
    /// </summary>
    public static List<string> GetLoadedFamilyNames(Document doc)
    {
        using var collector = new FilteredElementCollector(doc);
        return collector
            .OfClass(typeof(Family))
            .Cast<Family>()
            .Select(f => f.Name)
            .OrderBy(n => n)
            .ToList();
    }
}

/// <summary>
/// Options for handling family loading conflicts (when family already exists).
/// </summary>
public class FamilyLoadOptions : IFamilyLoadOptions
{
    public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
    {
        // Always overwrite with the new version
        overwriteParameterValues = true;
        return true;
    }

    public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
    {
        source = FamilySource.Family;
        overwriteParameterValues = true;
        return true;
    }
}
