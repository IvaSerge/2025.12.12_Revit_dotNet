using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Excel = Microsoft.Office.Interop.Excel;
using Wpf_MainWindow;
using BoqExport.FirstPageInfo;

namespace BoqExport
{
    internal static class SaveExcel
    {
        /// <summary>
        /// Generates file paths for Excel and PDF exports based on MainWindowViewModel data.
        /// </summary>
        /// <param name="window">The MainWindow containing the view model.</param>
        /// <returns>A dictionary with keys "XlsName", "PdfName", and "BoqTemplate" mapping to respective file paths.</returns>
        public static Dictionary<string, string> GetExportPath(MainWindow window)
        {
            var vm = (MainWindowViewModel)window.DataContext;
            string PathToSave = vm.FolderPath;
            string BoqNumber = vm.BoqNumber;
            string BoqRevision = vm.BoqRevision;
            string BoqPhase = vm.RevitBoqPhase;

            string XlsxPathToSave = PathToSave + "\\" + BoqNumber + "_XLSX[" + BoqRevision + "] - BOQ_" + BoqPhase + ".xlsx";
            string PdfPathToSave = PathToSave + "\\" + BoqNumber + "[" + BoqRevision + "] - BOQ_" + BoqPhase + ".pdf";

            string executionPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string templatePath = Path.Combine(executionPath, "boq_template.xlsx");

            return new Dictionary<string, string>
            {
                { "XlsName", XlsxPathToSave },
                { "PdfName", PdfPathToSave },
                { "BoqTemplate", templatePath }
            };
        }

        /// <summary>
        /// Copies the Excel template file to the specified destination path.
        /// </summary>
        /// <param name="copyFrom">Source path of the template file.</param>
        /// <param name="copyTo">Destination path for the copied file.</param>
        /// <exception cref="FileNotFoundException">Thrown if the source file does not exist.</exception>
        /// <exception cref="DirectoryNotFoundException">Thrown if the destination directory does not exist.</exception>
        /// <exception cref="IOException">Thrown if the copy operation fails.</exception>
        public static void CopyTemplateToPath(string copyFrom, string copyTo)
        {
            if (!File.Exists(copyFrom))
            {
                throw new FileNotFoundException("Template file not found.", copyFrom);
            }

            string directory = Path.GetDirectoryName(copyTo);
            if (!Directory.Exists(directory))
            {
                throw new DirectoryNotFoundException($"Destination directory '{directory}' does not exist.");
            }

            try
            {
                File.Copy(copyFrom, copyTo, true);
            }
            catch (Exception ex)
            {
                throw new IOException($"Failed to copy template from '{copyFrom}' to '{copyTo}'.", ex);
            }
        }

        /// <summary>
        /// Deletes a worksheet with the specified name from the workbook.
        /// </summary>
        /// <param name="sheetName">The name of the worksheet to delete.</param>
        /// <param name="workbook">The Excel workbook containing the worksheet.</param>
        /// <exception cref="Exception">Thrown if the worksheet is not found or deletion fails.</exception>
        public static void DeleteSheetByName(string sheetName, Excel.Workbook workbook)
        {
            Excel.Worksheet sheetToDelete = null;
            try
            {
                // Find the worksheet by name
                sheetToDelete = FindSheetByName(sheetName, workbook);
                if (sheetToDelete == null)
                {
                    throw new Exception($"Worksheet '{sheetName}' not found in the workbook.");
                }

                // Disable alerts to prevent user prompts during deletion
                workbook.Application.DisplayAlerts = false;

                // Delete the worksheet
                sheetToDelete.Delete();
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to delete worksheet '{sheetName}'.", ex);
            }
            finally
            {
                // Re-enable alerts
                if (workbook.Application != null)
                {
                    workbook.Application.DisplayAlerts = true;
                }

                // Release COM object
                if (sheetToDelete != null)
                {
                    Marshal.ReleaseComObject(sheetToDelete);
                }
            }
        }

        /// <summary>
        /// Exports all sheets in the workbook to a single PDF file in their standard order.
        /// </summary>
        /// <param name="workbook">The Excel workbook to export.</param>
        /// <param name="pdfPath">The file path where the PDF will be saved.</param>
        /// <exception cref="Exception">Thrown if the export fails or the path is invalid.</exception>
        public static void ExportPdf(Excel.Workbook workbook, string pdfPath)
        {
            try
            {
                // Ensure the destination directory exists
                string directory = System.IO.Path.GetDirectoryName(pdfPath);
                if (!System.IO.Directory.Exists(directory))
                {
                    throw new System.IO.DirectoryNotFoundException($"Destination directory '{directory}' does not exist.");
                }

                // Export the entire workbook to PDF
                workbook.ExportAsFixedFormat(
                    Type: Excel.XlFixedFormatType.xlTypePDF,           // Export as PDF
                    Filename: pdfPath,                                 // Output file path
                    Quality: Excel.XlFixedFormatQuality.xlQualityStandard, // Standard quality
                    IncludeDocProperties: true,                        // Include document properties
                    IgnorePrintAreas: false,                           // Respect print areas
                    OpenAfterPublish: true                            // Do not open PDF after export
                );
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to export workbook to PDF at '{pdfPath}'.", ex);
            }
        }

        public static void VerifyExcel()
        {
            try
            {
                var app = new Excel.Application();
                app.Quit();
                Marshal.ReleaseComObject(app);
            }
            catch (Exception ex)
            {
                throw new Exception("Excel COM failed. Check bitness or installation.", ex);
            }
        }

        /// <summary>
        /// Writes first page information to the "Cover" worksheet in the workbook.
        /// </summary>
        /// <param name="frstPageInfo">The FirstPageInfo object containing data to write.</param>
        /// <param name="workbook">The Excel workbook to write to.</param>
        /// <exception cref="Exception">Thrown if the Cover worksheet is not found or writing fails.</exception>
        public static void WriteFirstPage(FirstPageInfo.FirstPageInfo frstPageInfo, Excel.Workbook workbook)
        {
            Excel.Worksheet coverSheet = null;
            try
            {
                coverSheet = FindSheetByName("Cover", workbook);
                if (coverSheet == null)
                {
                    throw new Exception("Cover worksheet not found in the workbook.");
                }

                Excel.Range cell;
                cell = coverSheet.Range["A32"];
                cell.Value = frstPageInfo.ProjectString ?? "N/A";

                cell = coverSheet.Range["A33"];
                cell.Value = frstPageInfo.ShopName ?? "N/A";

                cell = coverSheet.Range["A34"];
                cell.Value = frstPageInfo.BoqNumber ?? "N/A";

                cell = coverSheet.Range["A44"];
                cell.Value = frstPageInfo.RevisionDate ?? "N/A";

                cell = coverSheet.Range["B44"];
                cell.Value = frstPageInfo.RevisionNumberOnPage ?? "N/A";

                cell = coverSheet.Range["C44"];
                cell.Value = frstPageInfo.RevisionDescription ?? "N/A";

                cell = coverSheet.Range["N44"];
                cell.Value = frstPageInfo.RevisionIssuedBy ?? "N/A";
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to write data to Excel.", ex);
            }
            finally
            {
                if (coverSheet != null) Marshal.ReleaseComObject(coverSheet);
            }
        }

        /// <summary>
        /// Writes sheet information to a new "Sheets" worksheet in the workbook.
        /// </summary>
        /// <param name="sheetsInfo">List of sheet data (SheetNumber, Name, RevisionNumberOnSheet).</param>
        /// <param name="workbook">The Excel workbook to write to.</param>
        /// <exception cref="Exception">Thrown if writing to the worksheet fails.</exception>
        public static void WriteSheetsInfo(List<List<string>> sheetsInfo, Excel.Workbook workbook)
        {
            Excel.Worksheet sheet = CreateWorksheetByName("Sheets", workbook);
            try
            {
                SetSheetsPageParameters(sheet, workbook.Application);
                FillInfoWithStyle(sheetsInfo, sheet);
                workbook.Save();
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to write data to Excel.", ex);
            }
            finally
            {
                if (sheet != null) Marshal.ReleaseComObject(sheet);
            }
        }

        /// <summary>
        /// Writes BOQ data to a new "Materials" worksheet in the workbook.
        /// </summary>
        /// <param name="boqText">List of BOQ data to write.</param>
        /// <param name="workbook">The Excel workbook to write to.</param>
        /// <exception cref="Exception">Thrown if writing to the worksheet fails.</exception>
        public static void WriteInfo(List<List<string>> boqText, Excel.Workbook workbook)
        {
            Excel.Worksheet materialsSheet = CreateWorksheetByName("Materials", workbook);
            try
            {
                SetMaterialPageParameters(materialsSheet, workbook.Application);
                FillInfoWithStyle(boqText, materialsSheet);
                workbook.Save();
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to write data to Excel.", ex);
            }
            finally
            {
                if (materialsSheet != null) Marshal.ReleaseComObject(materialsSheet);
            }
        }

        /// <summary>
        /// Writes cable journal data to a new "Cables" worksheet in the workbook.
        /// </summary>
        /// <param name="boqText">List of cable journal data to write.</param>
        /// <param name="workbook">The Excel workbook to write to.</param>
        /// <exception cref="Exception">Thrown if writing to the worksheet fails.</exception>
        public static void WriteCableJournal(List<List<string>> boqText, Excel.Workbook workbook)
        {
            Excel.Worksheet cablesSheet = CreateWorksheetByName("Cables", workbook);
            try
            {
                SetCablesPageParameters(cablesSheet, workbook.Application);
                FillInfoWithStyle(boqText, cablesSheet);
                workbook.Save();
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to write data to Excel.", ex);
            }
            finally
            {
                if (cablesSheet != null) Marshal.ReleaseComObject(cablesSheet);
            }
        }

        /// <summary>
        /// Creates a new worksheet by copying the "BOQ Sheets" template and naming it.
        /// </summary>
        /// <param name="nameSheet">The name for the new worksheet.</param>
        /// <param name="workbook">The Excel workbook to add the worksheet to.</param>
        /// <returns>The newly created worksheet.</returns>
        /// <exception cref="Exception">Thrown if the template sheet is not found or creation fails.</exception>
        private static Excel.Worksheet CreateWorksheetByName(string nameSheet, Excel.Workbook workbook)
        {
            // Hard-coded sheet used as template to create new tabs
            Excel.Worksheet sourceSheet = FindSheetByName("BOQ Sheets", workbook);
            Excel.Worksheet outSheet = null;

            try
            {
                if (sourceSheet == null)
                {
                    throw new Exception("Template worksheet 'BOQ Sheets' not found.");
                }

                // Copy template sheet to a new sheet
                sourceSheet.Copy(Type.Missing, workbook.Worksheets[workbook.Worksheets.Count]);
                outSheet = (Excel.Worksheet)workbook.Worksheets[workbook.Worksheets.Count];
                outSheet.Name = nameSheet;

                return outSheet;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to create worksheet '{nameSheet}'.", ex);
            }
            finally
            {
                if (sourceSheet != null) Marshal.ReleaseComObject(sourceSheet);
                // Note: outSheet is returned, so caller must release it
            }
        }

        /// <summary>
        /// Identifies header rows in BOQ data for styling purposes.
        /// </summary>
        /// <param name="boqText">List of BOQ data to analyze.</param>
        /// <returns>A dictionary with "Header1" and "Header2" indices.</returns>
        private static Dictionary<string, List<int>> GetHeaderIndices(List<List<string>> boqText)
        {
            List<int> header1Indices = new List<int> { 0 }; // First row is always Header 1
            List<int> header2Indices = new List<int> { 1 }; // Second row is always Header 2
            List<int> mainCellsIndices = new List<int>(); // Main cells


            for (int i = 2; i < boqText.Count; i++)
            {
                if (boqText[i].Count > 0 && boqText[i][0] == "") // Check first element for empty row
                {
                    if (i + 1 < boqText.Count) header1Indices.Add(i + 1); // Next row is Header 1
                    if (i + 2 < boqText.Count) header2Indices.Add(i + 2); // Row after is Header 2
                    continue;
                }

                bool indexIsHeader = header1Indices.Contains(i) || header2Indices.Contains(i);
                if (boqText[i][0] != "" && !indexIsHeader) // Cell with info
                {
                    mainCellsIndices.Add(i);
                }
            }

            return new Dictionary<string, List<int>>
            {
                { "Header1", header1Indices },
                { "Header2", header2Indices },
                { "MainCell", mainCellsIndices }
            };
        }

        /// <summary>
        /// Finds a worksheet with the specified name in the workbook.
        /// </summary>
        /// <param name="name">The name of the worksheet to find.</param>
        /// <param name="workbook">The Excel workbook to search in.</param>
        /// <returns>The worksheet if found; otherwise, null.</returns>
        /// <exception cref="Exception">Thrown if an error occurs while searching for the worksheet.</exception>
        private static Excel.Worksheet FindSheetByName(string name, Excel.Workbook workbook)
        {
            Excel.Worksheet sourceSheet = null;

            try
            {
                // Iterate through worksheets to find the matching name
                foreach (Excel.Worksheet sheet in workbook.Worksheets)
                {
                    if (sheet.Name == name)
                    {
                        sourceSheet = sheet;
                        break;
                    }
                }

                // Return null if not found (caller handles null case)
                return sourceSheet;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to find worksheet '{name}' in the workbook.", ex);
            }
        }

        /// <summary>
        /// Fills a worksheet with data and applies styles based on header indices.
        /// </summary>
        /// <param name="info">List of data to write.</param>
        /// <param name="worksheet">The worksheet to write to.</param>
        private static void FillInfoWithStyle(List<List<string>> info, Excel.Worksheet worksheet)
        {
            Dictionary<string, List<int>> headerIndices = GetHeaderIndices(info);
            List<int> header1Indices = headerIndices["Header1"];
            List<int> header2Indices = headerIndices["Header2"];
            List<int> mainCellIndices = headerIndices["MainCell"];


            for (int i = 0; i < info.Count; i++)
            {
                for (int j = 0; j < info[i].Count; j++)
                {
                    Excel.Range cell = (Excel.Range)worksheet.Cells[i + 1, j + 1];
                    cell.Value = info[i][j];

                    if (header1Indices.Contains(i))
                    {
                        cell.Style = "DiRootsFullNameTitleStyle";
                    }
                    else if (header2Indices.Contains(i))
                    {
                        cell.Style = "DiRootsHeaderStyle";
                    }
                    else if (mainCellIndices.Contains(i))
                    {
                        cell.Style = "DiRootsMain";
                    }
                    
                }
            }
        }

        /// <summary>
        /// Sets page layout and column widths for the "Sheets" worksheet.
        /// </summary>
        /// <param name="sheet">The worksheet to configure.</param>
        /// <param name="app">The Excel application instance.</param>
        private static void SetSheetsPageParameters(Excel.Worksheet sheet, Excel.Application app)
        {
            sheet.PageSetup.Orientation = Excel.XlPageOrientation.xlLandscape;
            sheet.PageSetup.Zoom = false;
            sheet.PageSetup.FitToPagesTall = false;

            sheet.PageSetup.LeftMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.RightMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.TopMargin = app.CentimetersToPoints(2);
            sheet.PageSetup.BottomMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.HeaderMargin = app.CentimetersToPoints(0);
            sheet.PageSetup.FooterMargin = app.CentimetersToPoints(0);

            sheet.Columns["A"].ColumnWidth = 65;
            sheet.Columns["B"].ColumnWidth = 120;
            sheet.Columns["C"].ColumnWidth = 7;
        }

        /// <summary>
        /// Sets page layout and column widths for the "Materials" worksheet.
        /// </summary>
        /// <param name="sheet">The worksheet to configure.</param>
        /// <param name="app">The Excel application instance.</param>
        private static void SetMaterialPageParameters(Excel.Worksheet sheet, Excel.Application app)
        {
            sheet.PageSetup.Orientation = Excel.XlPageOrientation.xlLandscape;
            sheet.PageSetup.Zoom = false;
            sheet.PageSetup.FitToPagesTall = false;

            sheet.PageSetup.LeftMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.RightMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.TopMargin = app.CentimetersToPoints(2);
            sheet.PageSetup.BottomMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.HeaderMargin = app.CentimetersToPoints(0);
            sheet.PageSetup.FooterMargin = app.CentimetersToPoints(0);

            sheet.Columns["A"].ColumnWidth = 70;
            sheet.Columns["B"].ColumnWidth = 10;
            sheet.Columns["C"].ColumnWidth = 55;
            sheet.Columns["D"].ColumnWidth = 30;
            sheet.Columns["E"].ColumnWidth = 23;
        }

        /// <summary>
        /// Sets page layout and column widths for the "Cables" worksheet.
        /// </summary>
        /// <param name="sheet">The worksheet to configure.</param>
        /// <param name="app">The Excel application instance.</param>
        private static void SetCablesPageParameters(Excel.Worksheet sheet, Excel.Application app)
        {
            sheet.PageSetup.Orientation = Excel.XlPageOrientation.xlLandscape;
            sheet.PageSetup.Zoom = false;
            sheet.PageSetup.FitToPagesTall = false;

            sheet.PageSetup.LeftMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.RightMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.TopMargin = app.CentimetersToPoints(2);
            sheet.PageSetup.BottomMargin = app.CentimetersToPoints(1);
            sheet.PageSetup.HeaderMargin = app.CentimetersToPoints(0);
            sheet.PageSetup.FooterMargin = app.CentimetersToPoints(0);

            sheet.Columns["A"].ColumnWidth = 30;
            sheet.Columns["B"].ColumnWidth = 10;
            sheet.Columns["C"].ColumnWidth = 40;
            sheet.Columns["D"].ColumnWidth = 40;
            sheet.Columns["E"].ColumnWidth = 10;
            sheet.Columns["F"].ColumnWidth = 35;
            sheet.Columns["G"].ColumnWidth = 28;
        }
    }
}