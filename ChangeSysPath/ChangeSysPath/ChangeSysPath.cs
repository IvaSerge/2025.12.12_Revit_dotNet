#region Namespaces
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using ChangeSysPath.ViewModel;
using ChangeSysPathWindow;
using System;
using System.Collections.Generic;
using System.Diagnostics;

#endregion

namespace ChangeSysPath
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]

    public class Command : IExternalCommand
    {
        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            try
            {
                Document doc = commandData.Application.ActiveUIDocument.Document;
                UIDocument uidoc = commandData.Application.ActiveUIDocument;

                MainWindow window = new MainWindow();
                WindowSettings.GetSettings(window);
                var vm = (MainWindowViewModel)window.DataContext;
                window.ShowDialog();

                bool isPressed = vm.OkWasPressed;
                if (isPressed)
                {
                    WindowSettings.SaveSettings(window);

                    // Main logic
                }

                return Result.Succeeded;

            }

            catch (Exception ex)
            {
                TaskDialog.Show("Error", $"An error occurred: {ex.Message}");
                message = ex.Message;
                return Result.Failed;

            }
        }
    }
}
