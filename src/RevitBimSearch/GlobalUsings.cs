// Resolve namespace conflicts between Autodesk.Revit.DB and System.IO.
// Autodesk.Revit.DB defines its own Path class, which shadows System.IO.Path.
global using Directory = System.IO.Directory;
global using DirectoryInfo = System.IO.DirectoryInfo;
global using DirectoryNotFoundException = System.IO.DirectoryNotFoundException;
global using File = System.IO.File;
global using FileInfo = System.IO.FileInfo;
global using FileNotFoundException = System.IO.FileNotFoundException;
global using Path = System.IO.Path;
global using SearchOption = System.IO.SearchOption;
