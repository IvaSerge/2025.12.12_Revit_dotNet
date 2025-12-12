#region Namespaces
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using static CalculateEstimatedLoad.ElectricalSystemInfoProvider;
using static CalculateEstimatedLoad.ElSysCalculator;
using static ElementGetter.ExtendedCollector;
#endregion

namespace CalculateEstimatedLoad
{
    [Transaction(TransactionMode.Manual)]
    public class Command : IExternalCommand
    {
        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Application app = uiapp.Application;
            Document doc = uidoc.Document;
            ElSysCalculator.boardCategory = GetCategoryByBicName(doc, "OST_ElectricalEquipment");
            ElSysCalculator.doc = doc;

            // Create and show the Yes/No dialog
            TaskDialog dialog = new TaskDialog("Confirmation");
            dialog.MainContent = "Do you want to start the script?";
            dialog.CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No;
            dialog.DefaultButton = TaskDialogResult.Yes; // Optional: Set default to Yes

            TaskDialogResult result = dialog.Show();

            if (result != TaskDialogResult.Yes)
            {
                // User chose No, so cancel the execution
                return Result.Cancelled;
            }

            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            #region Create ElSys calculation objects
            FamilySymbol TESTBOARDSYMBOL = GetTestBoardSymbol(ref doc);
            DistributionSysType elSysDistrType = GetDistributionalSystem(ref doc);

            IEnumerable<ElectricalSystem> systemsToCalculate = GetAllElSys(doc);
            //ElectricalSystem testSystem = doc.GetElement(new ElementId(14889668)) as ElectricalSystem;
            //IEnumerable<ElectricalSystem> systemsToCalculate = GetAllUpperSys(doc, testSystem);

            IEnumerable<ElSysCalculator> calcObj = systemsToCalculate.Select(sys => new ElSysCalculator(sys));

            List<ElSysCalculator> calcList = calcObj.ToList();
            #endregion

            using (Transaction transaction = new Transaction(doc, "Temporary transaction"))
            {
                transaction.Start();

                #region CreatePanel
                // Open subtransaction for creating electrical panel
                using (SubTransaction subOne = new SubTransaction(doc))
                {
                    subOne.Start();
                    FamilyInstance TESTBOARD = doc.Create.NewFamilyInstance
                        (
                            new XYZ(0, 0, 0),
                            TESTBOARDSYMBOL,
                             Autodesk.Revit.DB.Structure.StructuralType.NonStructural
                        );

                    TESTBOARD.get_Parameter(
                        BuiltInParameter.RBS_FAMILY_CONTENT_DISTRIBUTION_SYSTEM).Set(elSysDistrType.Id);

                    ElSysCalculator.TESTBOARD = TESTBOARD;
                    subOne.Commit();
                }
                #endregion

                calcList.ForEach(calc => {
                    try
                    {
                        calc.ParametersToSet();
                    }
                    catch (Exception ex)
                    {
                        string errSysID = calc.RvtElSys.Id.Value.ToString();
                        TaskDialog.Show("Error", "Calculation problems. Check system: "
                            + errSysID + " Error: " + ex.Message);
                    }
                });
                transaction.RollBack();
            }

            using (Transaction transaction = new Transaction(doc, "ElectricalCalculations"))
            {
                transaction.Start();
                using (SubTransaction changePath = new SubTransaction(doc))
                {
                    changePath.Start();
                    calcList.ForEach(calc =>
                    {
                        ElectricalSystem elSys = calc.RvtElSys;
                        ElectricalCircuitPathMode path_mode = elSys.CircuitPathMode;
                        if (path_mode == ElectricalCircuitPathMode.FarthestDevice)
                        {
                            elSys.CircuitPathMode = ElectricalCircuitPathMode.AllDevices;
                        }
                    });
                    doc.Regenerate();
                    changePath.Commit();
                }

                #region VoltageDrop
                calcList.ForEach(calc =>
                {
                    try
                    {
                        calc.CalculateVoltageDrop();
                    }
                    catch (Exception ex)
                    {
                        string errSysID = calc.RvtElSys.Id.Value.ToString();
                        TaskDialog.Show("Error", "System voltage drop failed. Check system: "
                            + errSysID + " Error: " + ex.Message);
                    }
                });

                CalculateOverallVD(ref calcList);

                #endregion

                #region SetParameters
                using (SubTransaction paramSet = new SubTransaction(doc))
                {
                    paramSet.Start();
                    calcList.ForEach(calc => calc.SetParameters());
                    paramSet.Commit();

                }

                transaction.Commit();
                #endregion
            }

            stopwatch.Stop();
            TimeSpan elapsedTime = stopwatch.Elapsed;

            // Convert the TimeSpan to "hh:mm:ss" format
            string formattedTime = $"{(int)elapsedTime.TotalHours:D2}:{elapsedTime.Minutes:D2}:{elapsedTime.Seconds:D2}";

            TaskDialog.Show("TaskDone", "Done: " + formattedTime);

            return Result.Succeeded;
        }
    }
}
