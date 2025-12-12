using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Wpf_MainWindow;
using PrintPDF.ViewModel;
using PrintPDF.RevitModel;
using PrintPDF.SheetsExport;
using TaskDialog = Autodesk.Revit.UI.TaskDialog;
using WindowSettings = PrintPDF.ViewModel.WindowSettings;

namespace PrintPDF
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class Command : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
                              ref string message,
                              ElementSet elements)
        {
            try
            {
                Document doc = commandData.Application.ActiveUIDocument.Document;
                UIDocument uidoc = commandData.Application.ActiveUIDocument;
                MainWindow window = new MainWindow();
                WindowSettings.GetSettings(window);
                string exportDwgReport;
                bool? result = window.ShowDialog();

                WindowSettings.DeselectAllElements(uidoc);

                if (result == true)
                {
                    List<ViewSheet> sheetsToPrint = GetRevitInfo.GetSheetsToPrint(doc, window);
                    string printToFolder = window.SelectedFolder;

                    // Print PDFs
                    printSheets.PrintSheets(doc, sheetsToPrint, printToFolder);


                    // Export DWGs
                    if (window.ExportDWGStatus == "1")
                    {
                        exportDWG.ExportViews(doc, sheetsToPrint, printToFolder);
                        exportDwgReport = "and exported to DWG ";
                    }
                    else
                    {
                        exportDwgReport = "";
                    }

                    string criteria = window.SeqNumberIsEnable ? $"SequenceNumber '{window.SequenceNumber}'" : $"DrawingNumber containing '{window.DrawingNumber}'";
                    string messageText = $"Printed {exportDwgReport}{sheetsToPrint.Count} sheets with {criteria} to '{printToFolder}'.";
                    TaskDialog.Show("Sheets Processed", messageText);

                    WindowSettings.SaveSettings(window);
                }

                return Result.Succeeded;
            }
            catch (ArgumentException ex)
            {
                TaskDialog.Show("Input Error", ex.Message);
                message = ex.Message;
                return Result.Failed;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Error", $"An unexpected error occurred: {ex.Message}");
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}