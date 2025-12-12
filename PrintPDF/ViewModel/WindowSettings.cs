using Wpf_MainWindow;
using System.Text.Json;
using System;
using System.IO;
using System.Reflection;
using Autodesk.Revit.UI; // Add this for UIDocument
using Autodesk.Revit.DB; // Add this for ElementId
using System.Collections.Generic; // Add this for List<T>

namespace PrintPDF.ViewModel
{
    public static class WindowSettings
    {
        // Define the settings file path based on the executing assembly's location
        private static readonly string SettingsFolder = Path.GetDirectoryName(
            Assembly.GetExecutingAssembly().Location);
        private static readonly string SettingsFilePath = Path.Combine(SettingsFolder, "settings.json");

        // Class to represent the settings data
        public class SettingsData
        {
            public string SequenceNumber { get; set; }
            public string DrawingNumber { get; set; }
            public string SelectedFolder { get; set; }
            public string PrinterName { get; set; }
            public string ExportDwg { get; set; }
        }

        public static SettingsData ReadJson()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    return JsonSerializer.Deserialize<SettingsData>(json);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to read settings: {ex.Message}");
            }
            return null;
        }

        public static void GetSettings(MainWindow window)
        {
            SettingsData settings = ReadJson();

            if (settings == null)
            {
                settings = new SettingsData
                {
                    SequenceNumber = "1",
                    DrawingNumber = "D-001",
                    SelectedFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    PrinterName = "Bluebeam PDF",
                    ExportDwg = "1"
                };
            }

            window.SetFieldValues(new Wpf_MainWindow.WindowSettings(
                settings.SequenceNumber,
                settings.DrawingNumber,
                settings.SelectedFolder,
                settings.PrinterName,
                settings.ExportDwg));
        }

        public static void SaveSettings(MainWindow window)
        {
            try
            {
                var settings = new SettingsData
                {
                    SequenceNumber = window.SequenceNumber,
                    DrawingNumber = window.DrawingNumber,
                    SelectedFolder = window.SelectedFolder,
                    ExportDwg = window.ExportDWGStatus
                };

                var options = new JsonSerializerOptions { WriteIndented = true }; // For pretty printing
                string json = JsonSerializer.Serialize(settings, options);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
            }
        }

        // New method to deselect all elements
        public static void DeselectAllElements(UIDocument uidoc)
        {
            if (uidoc == null)
            {
                System.Diagnostics.Debug.WriteLine("UIDocument is null.");
                return;
            }

            // Get the current selection
            ICollection<ElementId> currentSelection = uidoc.Selection.GetElementIds();

            // If there are selected elements, clear the selection
            if (currentSelection.Count > 0)
            {
                // Create an empty list of ElementIds
                List<ElementId> emptySelection = new List<ElementId>();

                // Set the selection to an empty list, effectively deselecting everything
                uidoc.Selection.SetElementIds(emptySelection);
            }
        }
    }
}