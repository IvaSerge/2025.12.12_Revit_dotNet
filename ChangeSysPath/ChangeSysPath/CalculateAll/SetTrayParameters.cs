using System.IO;
using System.Reflection;
using System.Text.Json;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ChangeSysPath.CalculationObjects;
using ElementGetter;


namespace ChangeSysPath.CalculateAll
{
    internal class SetTrayParameters
    {
        public static void SetTrayParamsToRevit(TrayNetManager trayNetManager)
        {
            GetTrayCircuitRelations(trayNetManager);
            GetTrayParameters(trayNetManager);
            GetMultyTags(trayNetManager);
            SetTrayParametersInRevit(trayNetManager);
        }

        // GetTrayCircuitRelations
        private static void GetTrayCircuitRelations(TrayNetManager trayNetManager)
        {
            List<ElSys> allSystemsInModel = trayNetManager.ElectricalSystems;
            foreach (ElSys elSysObject in allSystemsInModel)
            {
                long elSysId = elSysObject.RvtElSys.Id.Value;
                elSysObject.GetSortedElements();
                elSysObject.GetPathPoints(trayNetManager);
                foreach (Element trayElementFound in elSysObject.RunAlongTrays)
                {
                    long trayElementId = trayElementFound.Id.Value;
                    TrayRunElement trayRun = trayNetManager.TrayElements[trayElementId];
                    trayRun.SystemsInTray.Add(elSysObject.RvtElSys);
                    trayNetManager.TrayElements[trayElementId] = trayRun;
                }
            }
        }

        private static void GetTrayParameters(TrayNetManager trayNetManager)
        {
            // Define the settings file path based on the executing assembly's location
            string SettingsFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string SettingsFilePath = Path.Combine(SettingsFolder, "ParametersToSet.json");

            // Step 1: Read JSON file as string
            if (!File.Exists(SettingsFilePath))
            {
                string errorString = $"Error: File '{SettingsFilePath}' not found.";
                throw new IOException(errorString);
            }
            string jsonContent;
            try
            {
                jsonContent = File.ReadAllText(SettingsFilePath);
            }
            catch (IOException ex)
            {
                throw new IOException($"Error reading file '{SettingsFilePath}': {ex.Message}", ex);
            }

            // Step 2: Deserialize to Dictionary<string, string>
            Dictionary<string, string> jsonParams = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonContent);
            if (SettingsFilePath == null)
            {
                string errorString = "Error: Invalid JSON or empty file.";
                throw new IOException(errorString);
            }

            // Step 4. Set empty parameters
            string paramNeeded;
            string revitName;
            try
            {
                foreach (long keyTrayRun in trayNetManager.TrayElements.Keys)
                {
                    // Fill
                    paramNeeded = "cable tray fill";
                    if (trayNetManager.TrayElements[keyTrayRun].ParametersToSet.ContainsKey(paramNeeded)) { continue; }
                    revitName = jsonParams[paramNeeded];
                    trayNetManager.TrayElements[keyTrayRun].ParametersToSet.Add(paramNeeded, (revitName, ""));
                    // Weight
                    paramNeeded = "cable tray weight";
                    revitName = jsonParams[paramNeeded];
                    trayNetManager.TrayElements[keyTrayRun].ParametersToSet.Add(paramNeeded, (revitName, ""));
                    // Wire size
                    paramNeeded = "wire size";
                    revitName = jsonParams[paramNeeded];
                    trayNetManager.TrayElements[keyTrayRun].ParametersToSet.Add(paramNeeded, (revitName, ""));
                    // Wire info
                    paramNeeded = "wire info";
                    revitName = jsonParams[paramNeeded];
                    trayNetManager.TrayElements[keyTrayRun].ParametersToSet.Add(paramNeeded, (revitName, ""));
                }
            }
            catch (Exception ex)
            {
                throw new IOException($"ParameteresToSet.josn is of wrong format: {ex.Message}", ex);
            }
        }

        public static void GetMultyTags(TrayNetManager trayNetManager)
        {
            foreach (long keyId in trayNetManager.TrayElements.Keys)
            {
                long trayRunElementID = keyId;
                TrayRunElement trayRunElement = trayNetManager.TrayElements[keyId];
                Element rvtElement = trayRunElement.TrayElement;
                List<(string, string)> multyParametersList = new List<(string, string)>();
                foreach (ElectricalSystem electricalSystem in trayRunElement.SystemsInTray)
                {
                    (string, string) multyTagValues = GetWireTypeBySystem(electricalSystem);
                    multyParametersList.Add(multyTagValues);
                }

                if (multyParametersList.Count > 0)
                {
                    // Using LINQ to sort multyParametersList by (string, string).Item1
                    var sortedMultyParametersList = multyParametersList.OrderBy(x => x.Item1).ThenBy(x => x.Item2).ToList();
                    // Using LINQ to get wireSizeMultyString as sum of strings Item1 with break of line \n
                    string wireSizeMultyString = string.Join("\r\n", sortedMultyParametersList.Select(x => x.Item1));
                    // Using LINQ to get wireInfoMultyString as sum of strings Item2 with break of line \n
                    string wireInfoMultyString = string.Join("\r\n", sortedMultyParametersList.Select(x => x.Item2));
                    // WireSize
                    trayRunElement.ParametersToSet.TryGetValue("wire size", out (string, string) wireSize);
                    trayNetManager.TrayElements[keyId].ParametersToSet["wire size"] = (wireSize.Item1, wireSizeMultyString);
                    // WireInfo
                    trayRunElement.ParametersToSet.TryGetValue("wire info", out (string, string) wireInfo);
                    trayNetManager.TrayElements[keyId].ParametersToSet["wire info"] = (wireInfo.Item1, wireInfoMultyString);
                    //trayNetManager.TrayElements[keyId] = trayRunElement;
                }
            }
        }

        private static (string, string) GetWireTypeBySystem(ElectricalSystem electricalSystem)
        {
            // Step 1 - get Wire Size string
            // First try to get Cable Description.
            // If Cable Description is empty, take WireSizeString
            string wireSizeValue = "";
            string wireSize = ElementGetter.Parameters.GetParamVal(electricalSystem, "Cable Description");
            if (string.IsNullOrEmpty(wireSize) && electricalSystem.SystemType == ElectricalSystemType.PowerCircuit)
            {
                wireSize = electricalSystem.WireSizeString;
                if (!string.IsNullOrEmpty(wireSize))
                {
                    wireSizeValue = wireSize;
                }
            }
            else { wireSizeValue = wireSize; }
                // Step 2 - get Wire Info
                string panelName = electricalSystem.PanelName;
            string circuitNumber = electricalSystem.CircuitNumber;
            // Combine in one sgting
            string circuitFullInfo = $"{panelName}: {circuitNumber}";
            return (wireSizeValue, circuitFullInfo);
        }

        public static void SetTrayParametersInRevit(TrayNetManager trayNetManager)
        {
            Document doc = trayNetManager.Doc;
            // Start a transaction to modify the Revit model
            using (Transaction trans = new Transaction(doc, "Change tray parameters"))
            {
                trans.Start();

                try
                {
                    foreach (KeyValuePair<long, TrayRunElement> kvp in trayNetManager.TrayElements)
                    {
                        TrayRunElement trayRunElement = kvp.Value;
                        Element rvtElement = trayRunElement.TrayElement;

                        foreach (KeyValuePair<string, (string, string)> kvpParams in trayRunElement.ParametersToSet)
                        {
                            string paramName = kvpParams.Value.Item1;
                            string paramValue = kvpParams.Value.Item2;
                            ElementGetter.Parameters.SetParamVal(rvtElement, paramName, paramValue);
                        }
                    }
                    trans.Commit();
                }

                catch (Exception ex)
                {
                    trans.RollBack();
                    throw new IOException($"Can't set tray parameters. {ex}");
                }
            }

        }
    }
}
