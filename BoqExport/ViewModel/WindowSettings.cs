using Wpf_MainWindow;
using System.Text.Json;
using System;
using System.Globalization;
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
            /// <summary>Cable spare as a fraction (e.g. 0.1 for 10%).</summary>
            public double CableSpare { get; set; }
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

        /// <summary>
        /// Converts percent text from the window (e.g. "10") to a spare fraction (0.1).
        /// Throws if the value cannot be parsed as a number.
        /// </summary>
        private static double ParseCableSpareFromWindow(string cableSpareText)
        {
            if (string.IsNullOrWhiteSpace(cableSpareText) ||
                (!double.TryParse(cableSpareText, NumberStyles.Float, CultureInfo.InvariantCulture, out double percent) &&
                 !double.TryParse(cableSpareText, NumberStyles.Float, CultureInfo.CurrentCulture, out percent)))
            {
                throw new InvalidOperationException("Can't convert cable spare to number");
            }

            return percent / 100.0;
        }

        /// <summary>
        /// Converts spare percent text from the window (e.g. "10") to length coefficient (1.1).
        /// </summary>
        public static double GetCableSpareCoefficient(string cableSpareText)
        {
            return 1.0 + ParseCableSpareFromWindow(cableSpareText);
        }

        /// <summary>
        /// Converts a spare fraction (e.g. 0.1) to percent text for the window (e.g. "10").
        /// </summary>
        private static string FormatCableSpareForWindow(double cableSpareFraction)
        {
            return (cableSpareFraction * 100.0).ToString("0.##", CultureInfo.InvariantCulture);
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
                    CableSpare = 0.1, // 10%
                    FolderPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                };
            }

            var vm = (MainWindowViewModel)window.DataContext;
            vm.BoqNumber = settings.BoqNumber;
            vm.BoqRevision = settings.BoqRevision;
            vm.RevitSeqNumber = settings.RevitSeqNumber;
            vm.RevitBoqPhase = settings.ReivtBoqPhase;
            vm.CableSpare = FormatCableSpareForWindow(settings.CableSpare);
            vm.FolderPath = settings.FolderPath;
        }

        public static void SaveSettings(MainWindow window)
        {
            var vm = (MainWindowViewModel)window.DataContext;

            // Validate before writing; must stop script execution on failure
            double cableSpareFraction = ParseCableSpareFromWindow(vm.CableSpare);

            try
            {
                var settings = new SettingsData
                {
                    BoqNumber = vm.BoqNumber,
                    BoqRevision = vm.BoqRevision,
                    RevitSeqNumber = vm.RevitSeqNumber,
                    ReivtBoqPhase = vm.RevitBoqPhase,
                    CableSpare = cableSpareFraction,
                    FolderPath = vm.FolderPath
                };

                var options = new JsonSerializerOptions { WriteIndented = true }; // For pretty printing
                string json = JsonSerializer.Serialize(settings, options);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
            }
        }
    }
}
