using Autodesk.Revit.DB;
using Wpf_MainWindow;
using Excel = Microsoft.Office.Interop.Excel; // COM interop for Excel
using System.Runtime.InteropServices;
using BoqExport.FirstPageInfo;
using BoqExport.SheetsInfo;

namespace BoqExport
{
    public static partial class DataExport
    {
        /// <summary>
        /// Exports Revit data based on the provided document and window.
        /// </summary>
        /// <param name="doc">The active Revit document.</param>
        /// <param name="window">The MainWindow instance containing user input.</param>
        public static void ExportRevitData(Document doc, MainWindow window)
        {
            var vm = (MainWindowViewModel)window.DataContext;
            string BoqPhase = vm.RevitBoqPhase;
            string RvtSeqNum = vm.RevitSeqNumber;
            string BoqRev = vm.BoqRevision;
            string BoqNum = vm.BoqNumber;

            // Call method from RevitModel
            RvtObjGroup.Doc = doc;
            RvtObjGroup.BoqPhase = BoqPhase;

            // Window shows spare % (e.g. "10"); coefficient is 1 + 0.1 = 1.1
            RvtObjGroup.CableSpare = ViewModel.WindowSettings.GetCableSpareCoefficient(vm.CableSpare);
            var firstPageInfo = new FirstPageInfo.FirstPageInfo(doc, RvtSeqNum, BoqRev, BoqNum);

            // Get list of sheets in revision
            var SheetsListObj = new SheetsInfo.SheetsInfo();
            SheetsListObj.Doc = doc;
            SheetsListObj.RevitSeqNumber = RvtSeqNum;
            List<List<string>> sheetsList = SheetsListObj.GetSheetsInfo();
            
            // Get BOQ by objects
            List<List<string>> BoqElements = RevitModel.GetRevitInfo();
            List<List<string>> CableJournal = RevitModel.GetCableJournal();

            if ((BoqElements is null or { Count: 0 }) && (CableJournal is null or { Count: 0 }))
                {
                    throw new Exception($"No elements with '{BoqPhase}' parameter");
                }

            // Get export paths from GetExportPath
            Dictionary<string, string> filePaths = SaveExcel.GetExportPath(window);
            string excelPath = filePaths["XlsName"];
            string pdfPath = filePaths["PdfName"];
            string boqTemplate = filePaths["BoqTemplate"];

            // Copy template to destination
            SaveExcel.CopyTemplateToPath(boqTemplate, excelPath);

            // Open Excel and workbook once
            Excel.Application excelApp = null;
            Excel.Workbook workbook = null;
            try
            {
                excelApp = new Excel.Application();
                excelApp.Visible = true; // Run silently
                excelApp.DisplayAlerts = false; // Suppress prompts
                workbook = excelApp.Workbooks.Open(excelPath);

                // Pass workbook to methods
                // First page
                SaveExcel.WriteFirstPage(firstPageInfo, workbook);

                // Sheets tab
                SaveExcel.WriteSheetsInfo(sheetsList, workbook);

                // Materials tab
                if (BoqElements != null && BoqElements.Count > 0) { SaveExcel.WriteInfo(BoqElements, workbook); }

                // Cable journal tab
                if (CableJournal != null && CableJournal.Count > 0) { SaveExcel.WriteCableJournal(CableJournal, workbook); }

                // Delete sheet by name
                SaveExcel.DeleteSheetByName("BOQ Sheets", workbook);

                // Save changes and close
                SaveExcel.ExportPdf(workbook, pdfPath);
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to process Excel document.", ex);
            }
            finally
            {
                // Cleanup
                if (workbook != null)
                {
                    //workbook.Close();
                    Marshal.ReleaseComObject(workbook);
                }
                if (excelApp != null)
                {
                    //excelApp.Quit();
                    Marshal.ReleaseComObject(excelApp);
                }
            }
        }
    }
}