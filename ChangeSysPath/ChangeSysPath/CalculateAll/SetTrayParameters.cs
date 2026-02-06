using System.IO;
using System.Reflection;
using System.Text.Json;
using Autodesk.Revit.DB;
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
            SetTrayParametersInRevit(trayNetManager);
        }

        // GetTrayCircuitRelations
        private static void GetTrayCircuitRelations(TrayNetManager trayNetManager)
        {
            Dictionary<long, TrayRunElement> allTraysInModel = trayNetManager.TrayElements;
            List<ElSys> allSystemsInModel = trayNetManager.ElectricalSystems;
            foreach (ElSys elSysObject in allSystemsInModel)
            {
                elSysObject.GetSortedElements();
                elSysObject.GetPathPoints(trayNetManager);
                foreach (Element trayElementFound in elSysObject.RunAlongTrays)
                {
                    long trayElementId = trayElementFound.Id.Value;
                    allTraysInModel.TryGetValue(trayElementId, out TrayRunElement outObject);
                    outObject.SystemsInTray.Add(elSysObject.RvtElSys);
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

            // Step 3. Create dictionary with empty values
            Dictionary<string, (string, string)> revitParameters = new Dictionary<string, (string, string)>();
            string paramNeeded;
            string revitName;
            try
            {
                // Fill
                paramNeeded = "cable tray fill";
                revitName = jsonParams[paramNeeded];
                revitParameters.Add(paramNeeded, (revitName, ""));
                // Weight
                paramNeeded = "cable tray weight";
                revitName = jsonParams[paramNeeded];
                revitParameters.Add(paramNeeded, (revitName, ""));
                // Wire size
                paramNeeded = "wire size";
                revitName = jsonParams[paramNeeded];
                revitParameters.Add(paramNeeded, (revitName, ""));
                // Wire info
                paramNeeded = "wire info";
                revitName = jsonParams[paramNeeded];
                revitParameters.Add(paramNeeded, (revitName, ""));
            }
            catch (Exception ex)
            {
                throw new IOException($"ParateteresToSet.josn is of wrong format: {ex.Message}", ex);
            }

            // Step 4. Set empty parameters
            foreach (KeyValuePair<long, TrayRunElement> kvp in trayNetManager.TrayElements)
            {
                TrayRunElement trayRunElement = kvp.Value;
                trayRunElement.ParametersToSet = revitParameters;
            }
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
