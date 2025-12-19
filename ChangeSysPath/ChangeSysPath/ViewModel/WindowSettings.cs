using Autodesk.Revit.DB; // Add this for ElementId
using Autodesk.Revit.UI; // Add this for UIDocument
using ChangeSysPath.ViewModel;
using System;
using System.Collections.Generic; // Add this for List<T
using System.IO;
using System.Reflection;
using System.Text.Json;
using ChangeSysPathWindow;


namespace ChangeSysPath.ViewModel
{
    internal class WindowSettings
    {
        // Define the settings file path based on the executing assembly's location
        private static readonly string SettingsFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        private static readonly string SettingsFilePath = Path.Combine(SettingsFolder, "settings.json");

        // Class to represent the settings data
        public class SettingsData
        {
            public string ElementId { get; set; }
            public string SetTrayParams { get; set; }
            public string CheckHealth { get; set; }
            public string SetAllPath { get; set; }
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
                    ElementId = "ElementId",
                    SetTrayParams = "0",
                    CheckHealth = "0",
                    SetAllPath = "0",
                };
            }

            var vm = (MainWindowViewModel)window.DataContext;
            vm.ElementId = settings.ElementId;
            vm.SetTrayParams = settings.SetTrayParams;
            vm.CheckHealth = settings.CheckHealth;
            vm.SetAllPath = settings.SetAllPath;
        }

        public static void SaveSettings(MainWindow window)
        {
            try
            {
                var vm = (MainWindowViewModel)window.DataContext;
                var settings = new SettingsData
                {
                    ElementId = vm.ElementId,
                    SetTrayParams = vm.SetTrayParams,
                    CheckHealth = vm.CheckHealth,
                    SetAllPath = vm.SetAllPath,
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
