using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Autodesk.Revit.DB;


namespace ChangeSysPath.CalculationObjects
{
    /// <summary>
    /// Class <c>TrazNet</c> represents Net of connected trays in Revit
    /// Each Net must have it's own ID
    /// For fast access without reading Revit, all nets will be saved at class variable
    /// </summary>
    internal class TrayNet
    {
        public static Dictionary<string, TrayNet> TrayNets { get; set; } = new Dictionary<string, TrayNet>();

        public string NetName;
        public List<Autodesk.Revit.DB.Element> rvtInstances;

        public TrayNet(string netName)
        {
            this.NetName = netName;
        }

    }
}
