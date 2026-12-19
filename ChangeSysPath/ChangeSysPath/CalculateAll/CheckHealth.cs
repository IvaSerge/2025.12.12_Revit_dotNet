using ChangeSysPath;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ChangeSysPath.CalculationObjects;
using System.IO;
using System.Reflection;

namespace ChangeSysPath.CalculateAll
{
    internal class CheckHealth
    {
        public static bool CheckTraySysHealth(Autodesk.Revit.DB.Document doc, TrayNetManager trayNetManager)
        {
            List<string> cableNetErrorList = CableTrayNetsChecker(doc, trayNetManager);
            List<string> circuitsErrorList = CircuitsChecker(doc, trayNetManager);
            bool errorsFound = false;
            var allErrorList = new List<string>();
            allErrorList.AddRange(cableNetErrorList);
            allErrorList.AddRange(circuitsErrorList);
            if (allErrorList.Count > 0)
            {
                ErrorLogWriter(allErrorList);
                errorsFound = true;
            }

            return errorsFound;
        }

        private static List<string> CableTrayNetsChecker(Document doc, TrayNetManager trayNetManager)
        {
            // List to store error messages
            List<string> netErrorLog = new List<string>();
            // Get filteredElementCollector contained trays
            FilteredElementCollector collector = ChangeSysPath.Revit.ElementGetter.GetAllTraysCollector(doc);

            // Foreach tray read parameter "Cable Tray ID"
            foreach (Element elem in collector)
            {
                string cableTrayNetString = ElementGetter.Parameters.GetParamVal(elem, ParameterSettings.Name(ParameterSettings.NetId));
                bool hasId = long.TryParse(cableTrayNetString, out var elementId);
                TrayRunElement trayElement = new TrayRunElement(elem);
                if(trayNetManager.TrayElements.ContainsKey(elem.Id.Value))
                {
                    continue;
                }
                trayNetManager.TrayElements.Add(elem.Id.Value, trayElement);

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
                        string errorMsg = $"Net contains '-' symbol for Cable Tray: {cableTrayNetString}. Element: {elem.Id.ToString()}";
                        netErrorLog.Add(errorMsg);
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

                catch (UnsupportedCategoryException)
                {
                    // Wrong category must stop the script and be shown to the user, not written to the log.
                    throw;
                }
                catch (Exception ex)
                {
                    TrayNet emptyTrayNet = new TrayNet(cableTrayNetString);
                    trayNetManager.TrayNets.Add(cableTrayNetString, emptyTrayNet);
                    netErrorLog.Add($"{ex.Message}");
                }
            }
            return netErrorLog;
        }

        private static List<string> CircuitsChecker(Document doc, TrayNetManager trayNetManager)
        {
            // List to store error messages
            List<string> circuitErrorLog = new List<string>();

            // Get filteredElementCollector contained trays
            FilteredElementCollector elSysCollector = ChangeSysPath.Revit.ElementGetter.GetAllElSys(doc);

            // Foreach tray read parameter "Cable Tray ID"
            foreach (Element elem in elSysCollector)
            {

                ElectricalSystem electricalSystem = elem as ElectricalSystem;
                ElSys newElSys = null;
                string disableName = ParameterSettings.Name(ParameterSettings.DisablePathChange);
                Parameter disableParam = electricalSystem.LookupParameter(disableName);
                if (disableParam == null)
                {
                    throw new InvalidOperationException($"Parameter \"{disableName}\" not found in model.");
                }
                bool skip = disableParam.AsInteger() == 1;

                // Skip disabled circuits
                if (skip) { continue; }

                try
                {
                    newElSys = new ChangeSysPath.CalculationObjects.ElSys(electricalSystem);
                    if (newElSys.RvtBoard == null ) {continue;}
                }
                catch { continue; };

                // Skip electrical circuits, that not connected
                if (newElSys.RvtBoard == null ) {continue;}

                // checkNetIDs
                string[] trayIdsBySys = null;
                if (newElSys != null)
                {
                    try
                    {
                        trayIdsBySys = newElSys.NetNamesList;
                    }
                    catch { continue; }

                }

                if (trayIdsBySys == null || newElSys == null)
                {
                    continue;
                }

                foreach (string traySysName in trayIdsBySys)
                {
                    // Check if net not exists - that is mistake. Add this to error log
                    // Exclude electrical system with "NA"
                    bool stringIsEmpty = traySysName == null || traySysName == string.Empty || traySysName == "" || traySysName == "NA";
                    bool traySysExists = false;

                    if (stringIsEmpty) { continue; }

                    if (!stringIsEmpty)
                    {
                        try
                        {
                            traySysExists = trayNetManager.TrayNets.ContainsKey(traySysName);
                        }
                        catch
                        {
                            continue;
                        }
                    }

                    if (!traySysExists)
                    {
                        long circuitId = -1;
                        try
                        {
                            circuitId = electricalSystem.Id.Value;
                        }
                        catch { circuitId = -1; }

                        circuitErrorLog.Add($"Net not found. Check Net name: {traySysName} in circuit: {electricalSystem.Id.Value}");
                    }
                    trayNetManager.ElectricalSystems.Add(newElSys);
                }
            }

            return circuitErrorLog;
        }

        public static void ErrorLogWriter(List<string> totalErrorLog)
        {
            // Save errors to log file in the current DLL execution directory
            try
            {
                // Get the directory of the executing DLL
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string directory = Path.GetDirectoryName(dllPath);
                string logFilePath = Path.Combine(directory, "tray_net_.log");

                // Clear duplicates from totalErrorLog and sort alphabetically
                var uniqueErrorLog = totalErrorLog.Distinct().ToList();
                uniqueErrorLog.Sort();

                // Write errors to the log file
                File.WriteAllLines(logFilePath, uniqueErrorLog);

                // Open tray_net_.log in the default text editor (e.g., Notepad) if not already open
                try
                {
                    // Check if the file exists before attempting to open it
                    if (File.Exists(logFilePath))
                    {
                        // Use Process.Start to open the file with the default associated application
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = logFilePath,
                            UseShellExecute = true // This ensures the default application is used
                        });
                    }
                }
                catch (Exception openEx)
                {
                    // If the file is already open or there's another issue, log the error silently or handle as needed
                    // Since we can't add to the log file being opened, this could be output to a message box or ignored
                    System.Diagnostics.Debug.WriteLine($"Failed to open log file: {openEx.Message}");
                }
            }
            catch (Exception ex)
            {
                // If there's an error writing to the log file, throw an exception with details
                throw new ArgumentException($"Failed to write to log file: {ex.Message}");
            }
        }
    }
}
