using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace PrintPDF.SheetsExport
{
    public class printSheets
    {
        // Common method to ensure a file can be overwritten
        public static void EnsureFileCanBeOverwritten(string filePath, string fileType)
        {
            if (File.Exists(filePath))
            {
                try
                {
                    File.Delete(filePath);
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new IOException($"Cannot overwrite {fileType} file '{filePath}' because it is locked or access is denied.", ex);
                }
                catch (IOException ex)
                {
                    throw new IOException($"Cannot overwrite {fileType} file '{filePath}' because it is in use by another process.", ex);
                }
            }
        }

        private static PrintSetting GetPrintSettingBySheet(ViewSheet sheetToPrint)
        {
            Document doc = sheetToPrint.Document;

            string dllPath = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            string jsonFile = Path.Combine(dllPath, "db_sheet_settings.json");

            if (!File.Exists(jsonFile))
            {
                throw new FileNotFoundException($"JSON settings file not found at '{jsonFile}'.");
            }

            string jsonContent = File.ReadAllText(jsonFile);
            var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(jsonContent);

            var titleBlocks = new FilteredElementCollector(doc, sheetToPrint.Id)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .ToElements();

            if (!titleBlocks.Any())
            {
                string errorStr = $"No title block on the sheet '{sheetToPrint.SheetNumber}' found.";
                throw new ArgumentException(errorStr);
            }

            string settingName = null;
            foreach (Element tBlock in titleBlocks)
            {
                FamilySymbol tBlockSymbol = tBlock as FamilyInstance != null
                    ? (tBlock as FamilyInstance).Symbol
                    : doc.GetElement(tBlock.GetTypeId()) as FamilySymbol;

                if (tBlockSymbol == null) continue;

                string tBlockType = tBlockSymbol.Name;
                string tBlockFamily = tBlockSymbol.FamilyName;

                if (data.TryGetValue(tBlockFamily, out var dbFamily))
                {
                    if (dbFamily.TryGetValue(tBlockType, out settingName) && !string.IsNullOrEmpty(settingName))
                    {
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(settingName))
            {
                string errorStr = $"Print setting not in database. Check sheet: '{sheetToPrint.SheetNumber}'.";
                throw new ArgumentException(errorStr);
            }

            var printSettings = new FilteredElementCollector(doc)
                .OfClass(typeof(PrintSetting))
                .ToElements()
                .Cast<PrintSetting>();

            PrintSetting rvtPrintSetting = printSettings.FirstOrDefault(ps => ps.Name == settingName);
            if (rvtPrintSetting == null)
            {
                string errorStr = $"Print setting '{settingName}' not found in Revit.";
                throw new ArgumentException(errorStr);
            }

            return rvtPrintSetting;
        }

        /// <summary>
        /// Gets the latest revision string on the given sheet by sorting revisions by sequence number and retrieving the number for the last one.
        /// </summary>
        /// <param name="doc">The Revit document.</param>
        /// <param name="sheetToPrint">The sheet to get the latest revision from.</param>
        /// <returns>The latest revision string on the sheet.</returns>
        private static string GetLatestRevisionString(ViewSheet sheetToPrint)
        {
            Document doc = sheetToPrint.Document;
            IList<ElementId> revisionIds = sheetToPrint.GetAllRevisionIds();

            List<Revision> revisions = new List<Revision>();
            foreach (ElementId id in revisionIds)
            {
                revisions.Add(doc.GetElement(id) as Revision);
            }

            revisions = revisions.OrderBy(r => r.SequenceNumber).ToList();
            Revision latestRevision = revisions.Last();

            string latestRevisionString = sheetToPrint.GetRevisionNumberOnSheet(latestRevision.Id);
            
            string latestRevisionFormated;
            switch (latestRevisionString)
            {
                case null:
                    latestRevisionFormated = "[NA]";
                    break;

                case string s when int.TryParse(s, out int number):
                    latestRevisionFormated = $"[{number:00}]";
                    break;

                default:
                    latestRevisionFormated = $"[{latestRevisionString}]";
                    break;
            }

            return latestRevisionFormated;
        }

        private static string GetPathPDF(ViewSheet sheetToPrint, string startPath)
        {
            string sheetName = sheetToPrint.Name;
            string sheetNumber = sheetToPrint.SheetNumber;
            string latestRevisionFormated = GetLatestRevisionString(sheetToPrint);

            string pdfName = Path.Combine(startPath, $"{sheetNumber}{latestRevisionFormated} - {sheetName}.pdf");

            return pdfName;
        }

        /// <summary>
        /// Exports the given sheet to PDF using the specified folder, with a formatted filename including the latest revision.
        /// </summary>
        /// <param name="doc">The Revit document.</param>
        /// <param name="sheetToPrint">The sheet to export.</param>
        /// <param name="printToFolder">The folder path to export the PDF to.</param>
        private static void exportSheet(Document doc, ViewSheet sheetToPrint, string printToFolder)
        {
            // Step 1: Get correct view name and pat
            string fullFilePath = GetPathPDF(sheetToPrint, printToFolder);
            string sheetName = sheetToPrint.Name;
            string sheetNumber = sheetToPrint.SheetNumber;
            string latestRevisionFormated = GetLatestRevisionString(sheetToPrint);
            string pdfName = $"{sheetNumber}{latestRevisionFormated} - {sheetName}";
            ElementId viewId = sheetToPrint.Id;
            IList<ElementId> viewIdsList = new List<ElementId>();
            viewIdsList.Add(viewId);

            // Ensure the PDF file can be overwritten
            EnsureFileCanBeOverwritten(fullFilePath, "PDF");

            // Step 2: Set up PDF export options
            PDFExportOptions pdfOptions = new PDFExportOptions();
            pdfOptions.FileName = pdfName;  // Without extension; Revit adds .pdf
            pdfOptions.Combine = true;  // Combine into a single PDF (or false for separate files)
            pdfOptions.ColorDepth = ColorDepthType.Color;  // Or Grayscale
            pdfOptions.PaperFormat = ExportPaperFormat.Default;  //  Use shees size
            pdfOptions.PaperOrientation = PageOrientationType.Auto;
            pdfOptions.RasterQuality = RasterQualityType.High;
            pdfOptions.HideCropBoundaries = true;  // Optional: Hide crop marks
            pdfOptions.HideReferencePlane = true;  // Optional
            pdfOptions.HideScopeBoxes = true;
            pdfOptions.HideUnreferencedViewTags = true;
            pdfOptions.ZoomType = ZoomType.FitToPage;  // Or Zoom

            // Step 3: Export to a folder
            doc.Export(printToFolder, viewIdsList, pdfOptions);
        }

        public static void PrintSheets(Document doc, List<ViewSheet> sheetsToPrint, string printToFolder)
        {
            if (!Directory.Exists(printToFolder))
            {
                throw new ArgumentException($"The specified folder '{printToFolder}' does not exist.");
            }

            using (Transaction tx = new Transaction(doc, "Print Sheets"))
            {
                tx.Start();

                foreach (ViewSheet sheet in sheetsToPrint)
                {
                    //printSheet(doc, sheet, printToFolder, printerName);
                    exportSheet(doc, sheet, printToFolder);
                }

                tx.Commit();
            }
        }
    }
}