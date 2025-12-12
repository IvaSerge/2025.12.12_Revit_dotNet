using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BoqExport.ViewModel;
using Wpf_MainWindow;

namespace BoqExport
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class Command : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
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

                    SaveExcel.VerifyExcel();
                    // Main logic: Call ExportRevitData from DataExport
                    DataExport.ExportRevitData(doc, window);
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