using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PrintPDF.SheetsExport
{
    public class exportDWG
    {
        private static string DwgExportPath(string printToFolder)
        {
            string dwgExportPath = Path.Combine(printToFolder, "DWG");

            if (!Directory.Exists(dwgExportPath))
            {
                Directory.CreateDirectory(dwgExportPath);
            }

            return dwgExportPath;
        }

        private static string GetSheetName(ViewSheet sheet)
        {
            string sheetName = sheet.Name;
            string sheetNumber = sheet.SheetNumber;

            IList<ElementId> revisionsList = sheet.GetAllRevisionIds();
            if (revisionsList.Count == 0)
            {
                throw new InvalidOperationException($"No revisions found on sheet '{sheetNumber} - {sheetName}'.");
            }
            ElementId latestRevisionId = revisionsList[revisionsList.Count - 1];
            Revision latestRevision = sheet.Document.GetElement(latestRevisionId) as Revision;
            string latestRevisionString = sheet.GetRevisionNumberOnSheet(latestRevisionId);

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

            string dwgName = $"{sheetNumber}_DWG{latestRevisionFormated} - {sheetName}.dwg";

            return dwgName;
        }

        private static DWGExportOptions GetDwgExportOption(Document doc)
        {
            DWGExportOptions rvtOptions = DWGExportOptions.GetPredefinedOptions(doc, "AutoCAD Exports");
            if (rvtOptions == null)
            {
                throw new ArgumentException("Predefined DWG export option 'AutoCAD Exports' not found in the document.");
            }
            return rvtOptions;
        }

        private static void exportView(Document doc, ViewSheet sheetToExport, string dwgExportPath)
        {
            string dwgName = GetSheetName(sheetToExport);
            string fullFilePath = Path.Combine(dwgExportPath, dwgName);

            // Ensure the DWG file can be overwritten
            printSheets.EnsureFileCanBeOverwritten(fullFilePath, "DWG");

            ICollection<ElementId> dwgList = new List<ElementId> { sheetToExport.Id };
            DWGExportOptions dwgExportOptions = GetDwgExportOption(doc);

            doc.Export(dwgExportPath, dwgName, dwgList, dwgExportOptions);
        }

        private static void cleanDwgFolder(string dwgExportPath)
        {
            string[] files = Directory.GetFiles(dwgExportPath);

            foreach (string file in files)
            {
                if (!file.EndsWith(".dwg", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception ex)
                    {
                        throw new IOException($"Failed to delete artifact file '{file}': {ex.Message}", ex);
                    }
                }
            }
        }

        public static void ExportViews(Document doc, List<ViewSheet> sheetsToPrint, string printToFolder)
        {
            string dwgExportPath = DwgExportPath(printToFolder);

            foreach (ViewSheet sheet in sheetsToPrint)
            {
                exportView(doc, sheet, dwgExportPath);
            }

            cleanDwgFolder(dwgExportPath);
        }
    }
}