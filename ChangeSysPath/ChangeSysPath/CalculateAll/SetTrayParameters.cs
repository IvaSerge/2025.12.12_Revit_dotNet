using ChangeSysPath.Revit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using ElementGetter;
using ChangeSysPath.CalculationObjects;


namespace ChangeSysPath.CalculateAll
{
    internal class SetTrayParameters
    {
        public static void SetTrayParamsToRevit(TrayNetManager trayNetManager)
        {
            GetTrayCircuitRelations(trayNetManager);
        }

        // GetTrayCircuitRelations
        private static void GetTrayCircuitRelations(TrayNetManager trayNetManager)
        {
            Dictionary<long, TrayRunElement> allTraysInModel = trayNetManager.TrayElements;
            List<ElSys> allSystemsInModel = trayNetManager.ElectricalSystems;
            foreach (ElSys elSysObject in allSystemsInModel)
            {
                elSysObject.GetSortedElements();
                elSysObject.GetPathPoints(trayNetManager);
                foreach(Element trayElementFound in elSysObject.RunAlongTrays)
                {
                    long trayElementId = trayElementFound.Id.Value;
                    allTraysInModel.TryGetValue(trayElementId, out TrayRunElement outObject);
                    outObject.SystemsInTray.Add(elSysObject.RvtElSys);
                }
              
            }
        }

        //public static void WriteTrayParamsToFile()
        //{

        //}

        //private static void SetEmptyNameToNotUsedTrays(TrayNetManager trayNetManager)
        //{
        //    // first get all trays, that are used in the model

        //}
    }
}
