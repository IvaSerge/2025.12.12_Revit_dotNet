using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.UI;
using ChangeSysPath.ViewModel;
using ChangeSysPathWindow;
using ChangeSysPath.CalculationObjects;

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
            }
            // Condition 2: If CalculateAll is "1", get all paths points
            else if (vm.CalculateAll == "1")
            {
                GetAllPathsPoints();

                // Nested conditions under CalculateAll = "1"
                if (vm.SetTrayParams == "1")
                {
                    SetTrayParams();
                }
                if (vm.CheckHealth == "1")
                {
                    CheckHealth();
                }
                if (vm.SetAllPath == "0")
                {
                    SetAllPaths();
                }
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
                ElSys elSysObject = new ElSys(elecSystem);
                if (elSysObject.NetNamesList == null) { continue; }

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
        /// Retrieves all paths and points for calculation. (Dummy method)
        /// </summary>
        private static void GetAllPathsPoints()
        {
            // TODO: Implement logic for getting all paths and points
        }

        /// <summary>
        /// Sets tray parameters for paths. (Dummy method)
        /// </summary>
        private static void SetTrayParams()
        {
            // TODO: Implement logic for setting tray parameters
        }

        /// <summary>
        /// Checks the health of the paths or system. (Dummy method)
        /// </summary>
        private static void CheckHealth()
        {
            // TODO: Implement logic for checking health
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