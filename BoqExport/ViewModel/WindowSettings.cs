using Wpf_MainWindow;
using System.Text.Json;
using System;
using System.IO;
using System.Reflection;
using Autodesk.Revit.UI; // Add this for UIDocument
using Autodesk.Revit.DB; // Add this for ElementId
using System.Collections.Generic; // Add this for List<T

namespace BoqExport.ViewModel
{
    internal class WindowSettings
    {
        // Define the settings file path based on the executing assembly's location
        private static readonly string SettingsFolder = Path.GetDirectoryName(
            Assembly.GetExecutingAssembly().Location);
        private static readonly string SettingsFilePath = Path.Combine(SettingsFolder, "settings.json");

        // Class to represent the settings data
        public class SettingsData
        {
            public string BoqNumber { get; set; }
            public string BoqRevision { get; set; }
            public string RevitSeqNumber { get; set; }
            public string ReivtBoqPhase { get; set; }
            public string CableSpare { get; set; }
            public string FolderPath { get; set; }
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
                    BoqNumber = "BOQ",
                    BoqRevision = "0",
                    RevitSeqNumber = "1",
                    ReivtBoqPhase = "LP5",
                    CableSpare = "10",
                    FolderPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                };
            }

            var vm = (MainWindowViewModel)window.DataContext;
            vm.BoqNumber = settings.BoqNumber;
            vm.BoqRevision = settings.BoqRevision;
            vm.RevitSeqNumber = settings.RevitSeqNumber;
            vm.RevitBoqPhase = settings.ReivtBoqPhase;
            vm.CableSpare = settings.CableSpare ?? "10";
            vm.FolderPath = settings.FolderPath;
        }

        public static void SaveSettings(MainWindow window)
        {
            try
            {
                var vm = (MainWindowViewModel)window.DataContext;
                var settings = new SettingsData
                {
                    BoqNumber = vm.BoqNumber,
                    BoqRevision = vm.BoqRevision,
                    RevitSeqNumber = vm.RevitSeqNumber,
                    ReivtBoqPhase = vm.RevitBoqPhase,
                    CableSpare = vm.CableSpare,
                    FolderPath = vm.FolderPath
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
    }
}
