using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ElementGetter;

namespace ChangeSysPath.CalculationObjects
{
    internal class ElSys
    {
        public ElectricalSystem RvtElSys { get; set; }
        public List<FamilyInstance> SortedCiruitElements { get; set; }
        public string rvtIdString { get; set; }

        public ElSys(ElectricalSystem rvtElSys)
        {
            // Initialize the instance variable with the provided rvtElSys
            this.RvtElSys = rvtElSys;
            this.rvtIdString = rvtElSys.Id.ToString();
        }

        /// <summary>
        /// Retrieves a list of individual tray IDs from the "Cable Tray ID" parameter of the associated ElectricalSystem.
        /// The parameter value is expected to be a string of tray IDs separated by '-' (e.g., "tray1-tray2-tray3").
        /// </summary>
        /// <returns>A List<string> containing the individual tray IDs. Returns an empty list if the parameter is null or empty.</returns>
        public List<string> GetTrayIds()
        {
            List<string> splitedTrayIds = new List<string>();
            ElectricalSystem elSys = this.RvtElSys;
            string trayIdsString = ElementGetter.Parameters.GetParamVal(elSys, "Cable Tray ID");

            if (!string.IsNullOrEmpty(trayIdsString))
            {
                splitedTrayIds = trayIdsString.Split('-').ToList();
                splitedTrayIds = splitedTrayIds.Select(id => id.Trim()).Where(id => !string.IsNullOrEmpty(id)).ToList();

                return splitedTrayIds;
            }

            else { return null; }

        }
    }
}
