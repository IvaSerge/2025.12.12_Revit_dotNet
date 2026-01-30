using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;

namespace ChangeSysPath.CalculateAll
{
    internal class SetTrayParameters
    {
        public static void SetTrayParamsToRevit(Autodesk.Revit.DB.Document doc, TrayNetManager trayNetManager)
        {
            // Get all cable trays and cable fittings
            // Clean necessary parameters
            SetEmptyNameToNotUsedTrays(trayNetManager);
            // Start creating electrical systems
            // Write system path to separate file
            // Write tray-systems relations to separate file
            // Calculate cable tray fill based on cable size
            // Calculate cable weight based on cable type and size
            // Calculate tray weight based on type name
            // Set tray parameters to the Revit
        }
        public static void WriteTrayParamsToFile()
        {
            
        }

        private static void SetEmptyNameToNotUsedTrays(TrayNetManager trayNetManager)
        {
            // first get all trays, that are used in the model

        }
    }
}
