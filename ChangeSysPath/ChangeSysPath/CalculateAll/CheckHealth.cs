using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ChangeSysPath.CalculationObjects;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace ChangeSysPath.CalculateAll
{
    internal class CheckHealth
    {
        public static void CheckTraySysHealth(Autodesk.Revit.DB.Document doc, TrayNetManager trayNetManager)
        {
            // List to store error messages
            List<string> errorLog = new List<string>();

            // Get filteredElementCollector contained trays
            FilteredElementCollector collector = ChangeSysPath.Revit.ElementGetter.GetAllTraysCollector(doc);

            // Foreach tray read parameter "Cable Tray ID"
            foreach (Element elem in collector)
            {
                CableTray cableTray = elem as CableTray;
                string cableTrayNetString = ElementGetter.Parameters.GetParamVal(cableTray, "Cable Tray ID");

                try
                {
                    // Check if trayManager has "CableTrayID"
                    if (string.IsNullOrEmpty(cableTrayNetString))
                    {
                        continue;
                    }

                    // If contains "-" - raise naming error
                    if (cableTrayNetString.Contains("-"))
                    {
                        string errorMsg = $"Net contains '-' symbol for Cable Tray: {cableTrayNetString}";
                        errorLog.Add(errorMsg);
                        throw new ArgumentException(errorMsg);
                    }

                    // Check if net exists
                    if (trayNetManager.TrayNets != null && trayNetManager.TrayNets.ContainsKey(cableTrayNetString))
                    {
                        continue;
                    }

                    // Create TrayNet and Add it to trayNetManager
                    else
                    {
                        TrayNet newTrayNet = new TrayNet(cableTrayNetString, trayNetManager);
                        trayNetManager.TrayNets.Add(cableTrayNetString, newTrayNet);
                    }
                }
                catch (Exception ex)
                {
                    trayNetManager.TrayNets.Add(cableTrayNetString, null);
                    errorLog.Add($"{ex.Message}");
                }
            }

            // Save errors to log file in the current DLL execution directory
            try
            {
                // Get the directory of the executing DLL
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string directory = Path.GetDirectoryName(dllPath);
                string logFilePath = Path.Combine(directory, "tray_net_.log");

                // Write errors to the log file
                File.WriteAllLines(logFilePath, errorLog);
            }
            catch (Exception ex)
            {
                // If there's an error writing to the log file, add it as a comment or handle it as needed
                throw new ArgumentException(ex.Message);
            }
        }
    }
}
