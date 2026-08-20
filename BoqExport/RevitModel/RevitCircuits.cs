using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using static ElementGetter.Parameters;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BoqExport
{
    public class RevitCircuits : RvtObjGroup
    {
        private List<List<string>> NotSortedParams { get; set; }

        /// <summary>
        /// Initializes a new instance of the RevitCircuits class for OST_ElectricalSystems.
        /// </summary>
        public RevitCircuits()
        {
            BicString = "OST_ElectricalCircuit"; // Built-in category for Electrical Circuits
            this.NotSortedParams = GetNotSortedParameters();
        }

        /// <summary>
        /// Generates the Bill of Quantities (BOQ) for Electrical Circuits as a list of lists.
        /// </summary>
        public override List<List<string>> GetBoq()
        {
            // Get BOQ
            List<List<string>> outlist = this.NotSortedParams?.ToList() ?? null;
            if (outlist == null || outlist.Count == 0) return null;
            outlist = _GetGroupedList(outlist);
            return outlist;
        }

        public override List<List<string>> GetNotSortedParameters()
        {
            var outlist = new List<List<string>>();
            Element[] RevitElements = this._GetRevObjects();
            if (RevitElements == null) return null;
            List<List<string>> RvtParameterValues = this._GetObjectsParameters(RevitElements);
            return RvtParameterValues;
        }

        /// <summary>
        /// Retrieves parameters of the Electrical Circuit objects.
        /// </summary>
        protected override List<List<string>> _GetObjectsParameters(Element[] rvtElementsList)
        {
            var outlist = new List<List<string>>();
            foreach (Element circuit in rvtElementsList)
            {
                ElectricalSystem elSys = circuit as ElectricalSystem;
                var ParametersRow = new List<string>();

                // Info from Revit
                string sysType = GetParamVal(circuit, "RBS_ELEC_CIRCUIT_TYPE");
                string sysPanel = GetParamVal(circuit, "RBS_ELEC_CIRCUIT_PANEL_PARAM");
                string sysNum = GetParamVal(circuit, "RBS_ELEC_CIRCUIT_NUMBER");
                string sysSlot = elSys.StartSlot.ToString();
                string sysLoadName = GetParamVal(circuit, "RBS_ELEC_CIRCUIT_NAME");
                string wireType = _getWireType(elSys);
                string sysWireType = string.IsNullOrEmpty(wireType) ? "Wire type not found" : wireType;
                string sysLength = _getWireLength(elSys);
                double sysLengthSpareDouble = Math.Ceiling(double.Parse(sysLength) * RvtObjGroup.CableSpare);
                string sysLengthSpare = sysLengthSpareDouble.ToString();

                // XLSX info
                string boqNum = RvtObjGroup.BoqPhase;
                string commentXls = "";
                // add comment for cable with wire type like "5 runs of 3#150..."
                if (sysWireType.Contains("run"))
                {
                    commentXls = "* See comments";
                }

                ParametersRow.Add(sysType);         // 0
                ParametersRow.Add(sysPanel);        // 1
                ParametersRow.Add(sysNum);          // 2
                ParametersRow.Add(sysSlot);         // 3
                ParametersRow.Add(sysLoadName);     // 4
                ParametersRow.Add(sysWireType);     // 5
                ParametersRow.Add(sysLength);       // 6
                ParametersRow.Add(sysLengthSpare);  // 7
                ParametersRow.Add(boqNum);          // 8
                ParametersRow.Add(commentXls);      // 9

                outlist.Add(ParametersRow);
            }
            return outlist;
        }

        /// <summary>
        /// Groups a list of parameter values and calculates counts based on wire type.
        /// </summary>
        protected override List<List<string>> _GetGroupedList(List<List<string>> notSortedList)
        {
            var headerCat = new List<string> { "Cable", "", "", "", "" };
            string sparePercentLabel = ((RvtObjGroup.CableSpare - 1.0) * 100.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            var headerList = new List<string> { "Description", "Length", $"Length +{sparePercentLabel}% spare, m", "Change number", "Comments" };
            var footer = new List<string> { "", "", "", "", "" };
            var uniqueGroups = notSortedList
                .OrderBy(row => row[5])  // wire Type
                .GroupBy(row => (row[5], row[8], row[9]))
                .Select(g => new List<string>
                    {
                        g.Key.Item1, // Wire Type
                        g.Sum(row => int.Parse(row[6])).ToString(), // BOQ
                        g.Sum(row => int.Parse(row[7])).ToString(), // Comment
                        g.Key.Item2,
                        g.Key.Item3
                })
                .ToList();

            var outlist = new List<List<string>>
            {
                headerCat,
                headerList
            };
            outlist.AddRange(uniqueGroups);
            List<List<string>> commentsList = _AddComment(uniqueGroups, 4);
            outlist.AddRange(commentsList);
            outlist.Add(footer);

            return outlist;
        }

        /// <summary>
        /// Determines the wire type for an ElectricalSystem circuit.
        /// Returns standard wire type (name + size) for power circuits without description,
        /// or "Cable Description" parameter for circuits with a description, or null otherwise.
        /// </summary>
        /// <param name="electricalSystem">The ElectricalSystem circuit to analyze.</param>
        /// <returns>The wire type string, or null if not applicable.</returns>
        private static string _getWireType(ElectricalSystem electricalSystem)
        {
            if (electricalSystem == null) return null; // Return null if circuit is invalid

            // Get circuit system type and check conditions
            ElectricalSystemType circuitSystemType = electricalSystem.SystemType;
            bool isElectrical = circuitSystemType == ElectricalSystemType.PowerCircuit;
            bool isData = circuitSystemType == ElectricalSystemType.Data;
            bool haveDescription = !string.IsNullOrEmpty(GetParamVal(electricalSystem, "Cable Description"));

            // Conditions for cable types
            bool elecNonStandardCable = haveDescription; // Use description if present
            bool elecStandardCable = isElectrical && !haveDescription; // Standard cable for power circuits without description

            if (elecStandardCable)
            {
                WireType circuitWire = electricalSystem.WireType;
                string circuitWireName = "";
                if (circuitWire != null)
                {
                    // Get wire type name from SYMBOL_NAME_PARAM
                    circuitWireName = GetParamVal(circuitWire, "SYMBOL_NAME_PARAM")?.ToString() ?? "";
                    // Remove trailing dot (project-specific adjustment)
                    if (!string.IsNullOrEmpty(circuitWireName) && circuitWireName.EndsWith("."))
                    {
                        circuitWireName = circuitWireName.Substring(0, circuitWireName.Length - 1);
                    }
                }

                // Get wire size string, default to empty if null
                string circuitWireSize = electricalSystem.WireSizeString ?? "";
                if (string.IsNullOrEmpty(circuitWireSize))
                {
                    circuitWireSize = "";
                }

                return circuitWireName + " " + circuitWireSize; // Combine name and size
            }
            else if (elecNonStandardCable)
            {
                // Return Cable Description parameter value if present
                return GetParamVal(electricalSystem, "Cable Description")?.ToString() ?? "";
            }
            else
            {
                return ""; // Return empty string for data circuits or other cases
            }
        }

        /// <summary>
        /// Calculates the cable length of an electrical system in meters, rounded up to the nearest integer.
        /// Retrieves the length from the Revit electrical system, converts it from feet to meters, and returns it as a string.
        /// </summary>
        /// <param name="electricalSystem">The Revit electrical system object containing length data.</param>
        /// <returns>A string representing the cable length in meters, rounded up.</returns>
        private static string _getWireLength(ElectricalSystem electricalSystem)
        {
            Document doc = electricalSystem.Document;
            double cableLength = electricalSystem.Length;
            double cableLengthInMeter = GetMmByFt(cableLength) / 1000;
            cableLengthInMeter = Math.Ceiling(cableLengthInMeter);
            string cableLengthString = cableLengthInMeter.ToString();
            return cableLengthString;
        }

        private List<List<string>> _AddComment(List<List<string>> sortedList, int commentsIndex)
        {
            List<List<string>> commentsList = new List<List<string>>();

            // Use LINQ to check if ANY row's element at commentsIndex contains "* See comments"
            // (Safely handles rows with fewer elements using ElementAtOrDefault)
            bool hasSeeComments = sortedList.Any(row =>
                row.ElementAtOrDefault(commentsIndex) != null &&
                row[commentsIndex].Contains("* See comments", StringComparison.OrdinalIgnoreCase) // Case-insensitive for robustness
            );

            // Define the dynamic row length (commentsIndex + 1 for 0-based indexing)
            int rowLength = commentsIndex + 1;

            if (hasSeeComments)
            {
                // Create a flexible empty row with exactly 'rowLength' empty strings using LINQ (more efficient than a loop)
                var commentsRow = Enumerable.Repeat("", rowLength).ToList();
                commentsRow[0] = "* To get the full length, multiply by the number of runs.";
                commentsList.Add(commentsRow);
            }

            List<List<string>> outlist = new List<List<string>>();
            if (commentsList.Count > 0)
            {
                // Create dynamic header rows with the same 'rowLength' (pad with empty strings)
                var separatorRow = new List<string> { "|===============|" };
                separatorRow.AddRange(Enumerable.Repeat("", rowLength - 1)); // Add empties for remaining columns
                outlist.Add(separatorRow);

                var commentsHeaderRow = new List<string> { "Comments:" };
                commentsHeaderRow.AddRange(Enumerable.Repeat("", rowLength - 1)); // Add empties for remaining columns
                outlist.Add(commentsHeaderRow);

                outlist.AddRange(commentsList);
            }

            return outlist;
        }

        /// <summary>
        /// Groups a list of parameter values and calculates counts based on Panel and Circuit.
        /// </summary>
        public List<List<string>> CreateCableJournal()
        {
            var notSortedList = this.NotSortedParams;
            if (notSortedList == null) return null;

            var renamedNotSortedList = notSortedList
                   .Select(row =>
                   {
                       var newRow = new List<string>(row);
                       if (newRow[1].Contains(":"))
                       {
                           newRow[1] += " (junction box)";
                       }
                       return newRow;
                   })
                   .ToList();

            var headerList = new List<string> { "Panel", "Circuit", "Load name", "Wire", "L,m", "DCN", "Comments" };
            var footerList = new List<string> { "", "", "", "", "", "", "" };
            List<List<string>> sortedList = renamedNotSortedList
                .OrderBy(row => row[0]) // By circuit type
                .ThenBy(row => row[1])  // By panel
                .ThenBy(row => int.Parse(row[3])) // By circuit slot
                .GroupBy(row => row[1]) // Group by panel
                .SelectMany(g =>
                    new List<List<string>>
                    {
                        new List<string> { g.Key, "", "", "", "", "", "" }, // Panel header
                        headerList // Column headers
                    }
                    .Concat(
                        g.Select(row => new List<string>
                        {
                            g.Key,     // Panel name (0)
                            row[2],    // Circuit number (1)
                            row[4],    // Load name (2)
                            row[5],    // WireType (3)
                            row[7],    // L with spare (4)
                            row[8],    // DCN (5)
                            row[9]     // Comment (6)
                        })
                    .Concat(new[] { footerList })
                    )
                )
                .ToList();

            // Remove the very last footer (trailing empty row from final group)
            if (sortedList.Count > 0)
            {
                sortedList.RemoveAt(sortedList.Count - 1);
            }

            List<List<string>> commentsList = _AddComment(sortedList, 6);
            if (commentsList.Count > 0)
            {
                sortedList.AddRange(commentsList);
            }
            return sortedList;
        }
    }
}