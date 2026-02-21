using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.UI;
using ChangeSysPath.ViewModel;
using ChangeSysPathWindow;
using ChangeSysPath.CalculationObjects;
using ChangeSysPath.CalculateAll;
using ImportedElementGetter = ElementGetter;

namespace ChangeSysPath.Revit
{
    internal class ElecSysPath
    {
        /// <summary>
        /// Main method to execute logic based on MainWindowViewModel state.
        /// Evaluates conditions and calls the appropriate sub-method.
        /// </summary>
        /// <param name="vm">The MainWindowViewModel containing the state to evaluate.</param>
        public static void ExecuteLogic(MainWindowViewModel vm, Document doc, TrayNetManager trayNetManager)
        {
            
            if (vm == null)
            {
                // Safety check to avoid null reference issues
                return;
            }

            // Condition 1: If IsSingleObjectEnabled is "1", change single object path
            if (vm.IsSingleObjectEnabled == "1")
            {
                ChangeSingleObjectPath(vm.ElementId, doc, trayNetManager);
                TaskDialog.Show("Single Path", "The script executed without errors");

            }
            // Condition 2: If CalculateAll is "1", get all paths points
            else if (vm.CalculateAll == "1")
            {
                if (vm.CheckHealth == "1")
                {
                    bool errorsFound = false;
                    errorsFound = CheckHealth.CheckTraySysHealth(doc, trayNetManager);
                    if (errorsFound)
                    {
                        throw new InvalidOperationException($"Errors in model found. Resolve the errors before continue");
                    }

                }

                if (vm.SetTrayParams == "1")
                {
                    bool errorsFound = false;
                    errorsFound = SetTrayParameters.SetTrayParamsToRevit(trayNetManager);
                    if (errorsFound)
                    {
                        throw new InvalidOperationException($"Not critical errors found. See log file");
                    }
                }

                if (vm.SetAllPath == "1")
                {
                    SetAllPaths();
                }

                TaskDialog.Show("Calculate All", "The script executed without errors");
            }
        }

        /// <summary>
        /// Changes the path for a single selected object by retrieving and filtering associated electrical systems or circuits.
        /// Throws exceptions if the ElementId is invalid or no circuits are found for non-panel elements.
        /// </summary>
        /// <param name="elementIdStr">The string representation of the ElementId of the selected object.</param>
        /// <param name="doc">The Revit Document to access elements and systems.</param>
        /// <exception cref="ArgumentException">Thrown when ElementId is invalid or element cannot be found.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no electrical circuits are found for the element.</exception>
        private static void ChangeSingleObjectPath(string elementIdStr, Document doc, TrayNetManager trayNetManager)
        {
            var elecSystemsList = new List<ElectricalSystem>();
            elecSystemsList = ElementGetter.GetElSysByElemIdStr(elementIdStr, doc);


            // Be sure that Net is empty even from previous state
            List<ElSys> elSysObjectsList = new List<ElSys>();
            Queue<TrayNet> sysTrayNets = new Queue<TrayNet>();

            foreach (ElectricalSystem elecSystem in elecSystemsList)
            {
                string wireSize = ImportedElementGetter.Parameters.GetParamVal(elecSystem, "Cable Description");
                ElSys elSysObject = new ElSys(elecSystem);
                elSysObject.GetSortedElements();
                if (elSysObject.NetNamesList == null) { continue; }
                if (elSysObject.RvtBoard == null) { continue; }

                /// Create system net by system name
                foreach (string sysTrayName in elSysObject.NetNamesList)
                {
                    /// Check if net exists
                    if ( trayNetManager.TrayNets != null && trayNetManager.TrayNets.ContainsKey(sysTrayName) == true)
                    {
                        continue;
                    }
                    else
                    {
                        TrayNet newTrayNet = new TrayNet(sysTrayName, trayNetManager);
                        trayNetManager.TrayNets.Add(sysTrayName, newTrayNet);
                    }
                }

                elSysObject.GetPathPoints(trayNetManager);

                TestLines.TestLine.CreateLines(doc, elSysObject.Path, trayNetManager);

                // Start a transaction to modify the Revit model
                using (Transaction trans = new Transaction(doc, "Create System Path"))
                {
                    trans.Start();
                    try
                    {
                        elecSystem.SetCircuitPath(elSysObject.Path);
                        trans.Commit();
                    }
                    catch (Exception ex)
                    {
                        trans.RollBack();
                        TaskDialog.Show("Error", $"Failed to create path: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Sets all paths based on specific conditions. (Dummy method)
        /// </summary>
        private static void SetAllPaths()
        {
            // TODO: Implement logic for setting all paths
        }
    }
}