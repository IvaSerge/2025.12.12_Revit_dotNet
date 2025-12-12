using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using Wpf_MainWindow;

namespace PrintPDF.RevitModel
{
    public class GetRevitInfo
    {
        private static List<ViewSheet> GetSheetsBySeqNumber(Document doc, string sequenceNumber)
        {
            // Step 1: Validate and convert the SequenceNumber to an int
            if (string.IsNullOrWhiteSpace(sequenceNumber))
            {
                throw new ArgumentException("SequenceNumber cannot be empty or null.");
            }

            if (!int.TryParse(sequenceNumber, out int seqNumber))
            {
                throw new ArgumentException($"SequenceNumber '{sequenceNumber}' must be a valid integer.");
            }

            // Step 2: Collect all revisions in the document
            var revisions = new FilteredElementCollector(doc)
                .OfClass(typeof(Revision))
                .ToElements()
                .Cast<Revision>()
                .ToList();

            // Step 3: Find the revision with the matching SequenceNumber
            var revision = revisions.FirstOrDefault(r => r.SequenceNumber == seqNumber);
            if (revision == null)
            {
                throw new ArgumentException($"Revision with SequenceNumber '{sequenceNumber}' not found.");
            }
            ElementId revisionId = revision.Id;

            // Step 4: Collect all sheets
            var allSheets = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Sheets)
                .WhereElementIsNotElementType()
                .ToElements()
                .Cast<ViewSheet>()
                .ToList();

            // Step 5: Filter sheets that have the matching revision ID
            List<ViewSheet> rvtSheets = new List<ViewSheet>();
            foreach (var sheet in allSheets)
            {
                var revisionsOnSheet = sheet.GetAllRevisionIds();
                if (revisionsOnSheet.Contains(revisionId))
                {
                    rvtSheets.Add(sheet);
                }
            }

            // Step 6: Throw exception if no sheets are found
            if (!rvtSheets.Any())
            {
                throw new ArgumentException($"Sheets with SequenceNumber '{sequenceNumber}' not found.");
            }

            return rvtSheets;
        }

        private static List<ViewSheet> GetSheetsByDrNumber(Document doc, string drawingNumber)
        {
            // Step 1: Validate the DrawingNumber input
            if (string.IsNullOrWhiteSpace(drawingNumber))
            {
                throw new ArgumentException("DrawingNumber cannot be empty or null.");
            }

            // Step 2: Create a FilterRule using ParameterFilterRuleFactory for SHEET_NUMBER
            ElementId parameterId = new ElementId(BuiltInParameter.SHEET_NUMBER);
            FilterRule rule = ParameterFilterRuleFactory.CreateBeginsWithRule(parameterId, drawingNumber);

            // Step 3: Create an ElementParameterFilter using the rule
            ElementParameterFilter filter = new ElementParameterFilter(rule);

            // Step 4: Use FilteredElementCollector to get sheets matching the filter
            var sheets = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Sheets)
                .WhereElementIsNotElementType()
                .WherePasses(filter)
                .ToElements()
                .Cast<ViewSheet>()
                .ToList();

            // Step 5: Throw exception if no sheets are found
            if (!sheets.Any())
            {
                throw new ArgumentException($"Sheets with DrawingNumber begins with '{drawingNumber}' not found.");
            }

            return sheets;
        }

        public static List<ViewSheet> GetSheetsToPrint(Document doc, MainWindow window)
        {
            bool seqNumberIsEnable = window.SeqNumberIsEnable;

            if (seqNumberIsEnable)
            {
                return GetSheetsBySeqNumber(doc, window.SequenceNumber);
            }
            else
            {
                return GetSheetsByDrNumber(doc, window.DrawingNumber);
            }
        }
    }
}