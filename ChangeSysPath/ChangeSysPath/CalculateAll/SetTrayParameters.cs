using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ChangeSysPath.CalculationObjects;
using ElementGetter;


namespace ChangeSysPath.CalculateAll
{
    internal class SetTrayParameters
    {
        public static bool SetTrayParamsToRevit(TrayNetManager trayNetManager)
        {
            bool errorsFound = false;
            var allErrorList = new List<string>();
            GetTrayCircuitRelations(trayNetManager);
            GetTrayParameters(trayNetManager);
            GetMultyTags(trayNetManager);
            List<string> cableErrors = GetTrayWeightAndFill(trayNetManager);
            SetTrayParametersInRevit(trayNetManager);

            // Save errors after execution to ErrorLog
            allErrorList.AddRange(cableErrors);
            if (allErrorList.Count > 0)
            {
                CheckHealth.ErrorLogWriter(allErrorList);
                errorsFound = true;
            }

            return errorsFound;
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

        public static List<string> GetTrayWeightAndFill(TrayNetManager trayNetManager)
        {
            // List to store error messages
            List<string> errorLog = new List<string>();

            // Define the settings file path based on the executing assembly's location
            string cableJsonFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string cableJsomFilePathCu = Path.Combine(cableJsonFolder, "CableCatalogue.json");
            string cableJsomFilePathAl = Path.Combine(cableJsonFolder, "CableCatalogue_AL.json");
            Dictionary<string, CableInfo> CableCatalogueCu = CableInfo.GetCableCatalogue(cableJsomFilePathCu);
            Dictionary<string, CableInfo> CableCatalogueAl = CableInfo.GetCableCatalogue(cableJsomFilePathAl);

            // Aluminium cable type names (substring match in Cable Description / wire size line)
            List<string> aluminiumCableTypes = new List<string>();
            aluminiumCableTypes.Add("NAYCWY");
            aluminiumCableTypes.Add("NAYY");

            // Size-key extractors: drop everything before the catalogue size token.
            // Order matters: "2 runs of 3-#120..." also contains "\d+-#", so runs must be first.
            //   runs:  "2 runs of 3-#120, 1-#70"
            //   size:  "3-#16, 1-#16 mm, 1-#16"
            // Other keys (3x(1x150), LAN, fiber, …) stay as full cableLine.
            Regex runsSizeRegex = new Regex(@"\d+\s+runs\s+of\s+.+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            Regex plainSizeRegex = new Regex(@"\d+-#.+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            foreach (long keyId in trayNetManager.TrayElements.Keys)
            {
                long trayRunElementID = keyId;
                TrayRunElement trayRunElement = trayNetManager.TrayElements[keyId];
                Element rvtElement = trayRunElement.TrayElement;
                // Fittings have no run cross-section. Curve elements are round or rectangular.
                if (IsNetFitting(rvtElement)) { continue; }
                CrossSection section = GetCrossSection(rvtElement);
                double areaTray = section.AreaMm2;

                // Check if tray element has WireInfo. Skip if it is empty
                trayRunElement.ParametersToSet.TryGetValue("wire size", out (string, string) wireInfo);
                string wireInfoString = wireInfo.Item2;
                if (string.IsNullOrEmpty(wireInfoString)) { continue; }

                // Split the string by \r\n and trim each line (removes leading/trailing whitespace)
                string[] cableLinesRaw = wireInfoString.Split(new[] { "\r\n" }, StringSplitOptions.None);
                List<string> cableLines = new List<string>();
                foreach (string rawLine in cableLinesRaw)
                {
                    cableLines.Add(rawLine.Trim());
                }

                // For every cableString in Multistring list check if this string in CableCatalogue
                // Get weight from size from Catalogue
                double areaOccupied = 0;

                foreach (string cableLine in cableLines)
                {
                    // skip empty cable size
                    if (string.IsNullOrEmpty(cableLine))
                    {
                        continue;
                    }

                    // Choose catalogue: Al if line contains any aluminium type, otherwise Cu
                    Dictionary<string, CableInfo> cableCatalogue = CableCatalogueCu;
                    foreach (string alType in aluminiumCableTypes)
                    {
                        if (cableLine.IndexOf(alType, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            cableCatalogue = CableCatalogueAl;
                            break;
                        }
                    }

                    // Extract size key so it matches catalogue JSON keys.
                    // Cable Description may be "NAYCWY 3-#16, 1-#16" or "2 runs of 3-#120, 1-#70".
                    string sizeKey = cableLine.Trim();
                    Match runsMatch = runsSizeRegex.Match(cableLine);
                    if (runsMatch.Success)
                    {
                        sizeKey = runsMatch.Value.Trim();
                    }
                    else
                    {
                        Match plainMatch = plainSizeRegex.Match(cableLine);
                        if (plainMatch.Success)
                        {
                            sizeKey = plainMatch.Value.Trim();
                        }
                        // else: keep full cableLine (3x(1x150), LAN, fiber, GameChanger, …)
                    }

                    // Prefer extracted sizeKey; fall back to full line (e.g. "NYY-J 5-#4, 1-#4 mm, 1-#4")
                    CableInfo cableInfo = null;
                    bool foundInCatalogue = cableCatalogue.TryGetValue(sizeKey, out cableInfo);
                    if (!foundInCatalogue && !string.Equals(sizeKey, cableLine, StringComparison.Ordinal))
                    {
                        foundInCatalogue = cableCatalogue.TryGetValue(cableLine.Trim(), out cableInfo);
                    }

                    if (foundInCatalogue)
                    {
                        // Calculate cable tray fill
                        // Rule for preventing cables from getting stuck during installation or routing:
                        //   Cables are assumed to not get stuck if their cross-sectional area > 25 mm²
                        //   AND their outer diameter > 23 mm. For smaller cables, additional precautions may be needed.
                        // Occupied cross-section calculation in the cable tray:
                        //   For simplicity and safety, the cross-sectional area occupied by a single cable
                        //   in the tray is calculated as: (cable diameter as width) * (cable diameter + tray height as effective height).
                        //   This conservative approach accounts for the cable's shape and tray dimensions,
                        //   ensuring no overlapping or tight fits that could cause issues.
                        // Implication for tray fill:
                        //   This means the full vertical space above the cable (up to the tray height) cannot
                        //   be reused by other cables in the same "layer" or position. It is treated as fully
                        //   occupied to prevent jamming, bending, or installation difficulties, even if
                        //   physically some space might remain unused.
                        double occupiedByCable = 0;
                        double cableDiameter = cableInfo.Diameter_mm;
                        double cableWidth = cableInfo.Width_mm;
                        if (section.IsRound)
                        {
                            // Round container: cable area is a circle. The tray height rule does not apply.
                            double cableSize = Math.Max(cableDiameter, cableWidth);
                            occupiedByCable = Math.PI * cableSize * cableSize / 4.0;
                        }
                        else if (cableDiameter < 23.0)
                        {
                            occupiedByCable = cableWidth * cableDiameter;
                        }
                        else
                        {
                            occupiedByCable = cableWidth * section.HeightMm;
                        }
                        areaOccupied += occupiedByCable;
                    }
                    else
                    {
                        string errorCableString = $"Cable is not in Catalogue: {cableLine}";
                        errorLog.Add(errorCableString);
                        continue;
                    }
                }

                // Cable tray Fill
                if (areaOccupied > 0)
                {
                    int totalFill = (int)Math.Ceiling(areaOccupied * 100 / areaTray);
                    trayRunElement.ParametersToSet.TryGetValue("cable tray fill", out (string, string) trayFill);
                    trayNetManager.TrayElements[keyId].ParametersToSet["cable tray fill"] = (trayFill.Item1, totalFill.ToString());
                }

                // For each rvtElement get Heigt and Width
                // Calculate crosssections and get crosssection %
                // Write parameter to TrayElements.ParametersToSet[]

            }

            return errorLog;
        }

        private readonly struct CrossSection
        {
            public bool IsRound { get; }
            public double AreaMm2 { get; }
            public double HeightMm { get; }

            public CrossSection(bool isRound, double areaMm2, double heightMm)
            {
                IsRound = isRound;
                AreaMm2 = areaMm2;
                HeightMm = heightMm;
            }
        }

        // Nominal diameter built-ins. A category has only one of these.
        private static readonly BuiltInParameter[] DiameterParameters = new[]
        {
            BuiltInParameter.RBS_CONDUIT_DIAMETER_PARAM,
            BuiltInParameter.RBS_PIPE_DIAMETER_PARAM,
            BuiltInParameter.RBS_CURVE_DIAMETER_PARAM,
        };

        // Rectangular pairs. Cable tray and duct do not share the same parameters.
        private static readonly (BuiltInParameter Width, BuiltInParameter Height)[] RectangularParameters = new[]
        {
            (BuiltInParameter.RBS_CABLETRAY_WIDTH_PARAM, BuiltInParameter.RBS_CABLETRAY_HEIGHT_PARAM),
            (BuiltInParameter.RBS_CURVE_WIDTH_PARAM, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM),
        };

        /// <summary>
        /// Container area in mm².
        /// Round if a positive Diameter built-in exists.
        /// Rectangular if Width and Height exist.
        /// Unusual shapes are rejected before Width x Height, because an oval duct also has those parameters.
        /// </summary>
        private static CrossSection GetCrossSection(Element elem)
        {
            if (TryGetDiameterMm(elem, out double diameterMm))
            {
                double area = Math.PI * diameterMm * diameterMm / 4.0;
                return new CrossSection(true, area, 0);
            }

            // Extension point for oval and other non-circular, non-rectangular sections.
            // Oval area, when needed: PI * (width / 2) * (height / 2).
            if (IsUnusualCrossSection(elem))
            {
                throw new InvalidOperationException(
                    $"Element \"{elem.Name}\" (Id {elem.Id}). Unusual cross-section is not supported.");
            }

            if (TryGetWidthHeightMm(elem, out double widthMm, out double heightMm))
            {
                return new CrossSection(false, widthMm * heightMm, heightMm);
            }

            throw new InvalidOperationException(
                $"Element \"{elem.Name}\" (Id {elem.Id}). Neither Diameter nor Width x Height was found.");
        }

        private static bool TryGetDiameterMm(Element elem, out double diameterMm)
        {
            foreach (BuiltInParameter bip in DiameterParameters)
            {
                if (TryGetLengthMm(elem, bip, out diameterMm))
                {
                    return true;
                }
            }

            diameterMm = 0;
            return false;
        }

        private static bool TryGetWidthHeightMm(Element elem, out double widthMm, out double heightMm)
        {
            foreach ((BuiltInParameter widthBip, BuiltInParameter heightBip) in RectangularParameters)
            {
                if (TryGetLengthMm(elem, widthBip, out widthMm) && TryGetLengthMm(elem, heightBip, out heightMm))
                {
                    return true;
                }
            }

            widthMm = 0;
            heightMm = 0;
            return false;
        }

        private static bool TryGetLengthMm(Element elem, BuiltInParameter bip, out double mm)
        {
            mm = 0;
            Parameter parameter = elem.get_Parameter(bip);
            if (parameter == null || !parameter.HasValue || parameter.StorageType != StorageType.Double)
            {
                return false;
            }

            mm = ElementGetter.Parameters.GetMmByFt(parameter.AsDouble());
            return mm > 0.01;
        }

        /// <summary>
        /// True for shapes that are neither a circle nor a rectangle.
        /// Oval duct is detected by connector shape. Replace the caller throw with an area formula to support it.
        /// </summary>
        private static bool IsUnusualCrossSection(Element elem)
        {
            ConnectorManager connectorManager = null;
            if (elem is MEPCurve mepCurve)
            {
                connectorManager = mepCurve.ConnectorManager;
            }

            if (connectorManager == null)
            {
                return false;
            }

            foreach (Connector connector in connectorManager.Connectors)
            {
                if (connector.Shape == ConnectorProfileType.Oval)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNetFitting(Element elem)
        {
            if (elem?.Category == null)
            {
                return false;
            }

            ElementId categoryId = elem.Category.Id;
            foreach (BuiltInCategory bic in TrayNet.NetCategories[TrayNet.NetObjectKind.Fittings])
            {
                if (categoryId == new ElementId(bic))
                {
                    return true;
                }
            }

            return false;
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
