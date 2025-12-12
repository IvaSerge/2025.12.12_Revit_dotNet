using System;
using System.Collections.Generic;
using System.Linq; // For LINQ queries
using Autodesk.Revit.DB;

namespace BoqExport.SheetsInfo
{
    internal class SheetsInfo
    {
        public Document Doc { get; set; }
        public string RevitSeqNumber { get; set; }

        public SheetsInfo()
        {
            // Empty constructor; properties are initialized via setters
        }

        /// <summary>
        /// Retrieves a list of Revit sheets associated with the specified revision.
        /// </summary>
        /// <param name="revision">The revision to filter sheets by.</param>
        /// <returns>
        /// A list of ViewSheet objects that have the specified revision applied,
        /// or null if no sheets match.
        /// </returns>
        private List<ViewSheet> GetSheetsByRevision(Revision revision)
        {
            // Initialize output list
            var outlist = new List<ViewSheet>();

            // Step 1: Collect all sheets
            var rvtSheets = new FilteredElementCollector(this.Doc)
                .OfCategory(BuiltInCategory.OST_Sheets)
                .WhereElementIsNotElementType()
                .Cast<ViewSheet>();

            // Step 2: Filter sheets by revision
            foreach (ViewSheet sheet in rvtSheets)
            {
                // Check if the target revision is applied to the sheet
                bool hasRevision = sheet.GetAllRevisionIds()
                    .Contains(revision.Id);

                if (hasRevision)
                {
                    outlist.Add(sheet);
                }
            }

            // Step 3: Return null if empty, else return unsorted list
            if (!outlist.Any())
            {
                return null;
            }

            return outlist;
        }

        /// <summary>
        /// Retrieves sorted sheet information for sheets associated with the revision sequence number,
        /// with header rows prepended.
        /// Each entry includes the sheet number, name, and revision number on the sheet.
        /// </summary>
        /// <returns>
        /// A sorted list of sheet information (SheetNumber, Name, RevisionNumberOnSheet),
        /// starting with header rows ["Sheets list", "", ""] and ["Sheet number", "Sheet Name", "Rev."],
        /// or null if no sheets match or the revision is not found.
        /// </returns>
        public List<List<string>> GetSheetsInfo()
        {
            // Parse RevitSeqNumber (no validation, assume it's a valid integer)
            int revSeqNumber = int.Parse(this.RevitSeqNumber);

            // Find the revision to get its Id
            var revisions = new FilteredElementCollector(this.Doc)
                .OfClass(typeof(Revision))
                .Cast<Revision>();
            Revision targetRevision = revisions.FirstOrDefault(r => r.SequenceNumber == revSeqNumber);
            if (targetRevision == null)
            {
                return null; // No matching revision found
            }

            // Get sheets using private method
            List<ViewSheet> rvtSheets = this.GetSheetsByRevision(targetRevision);
            if (rvtSheets == null)
            {
                return null; // No sheets match
            }

            // Define header rows
            var firstRows = new List<List<string>>
            {
                new List<string> { "Sheets list", "", "" },
                new List<string> { "Sheet number", "Sheet Name", "Rev." }
            };

            // Build output list
            var outlist = new List<List<string>>();
            foreach (ViewSheet sheet in rvtSheets)
            {
                outlist.Add(new List<string>
                {
                    sheet.SheetNumber, // e.g., "A101"
                    sheet.Name,        // e.g., "Floor Plan"
                    sheet.GetRevisionNumberOnSheet(targetRevision.Id) // e.g., "1"
                });
            }

            // Prepend headers and sort by SheetNumber
            if (!outlist.Any())
            {
                return firstRows; // Return headers only if no sheets
            }

            outlist = firstRows.Concat(outlist.OrderBy(row => row[0])).ToList();

            return outlist;
        }
    }
}