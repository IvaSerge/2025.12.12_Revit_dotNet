using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;

namespace BoqExport
{
    public static partial class RevitModel
    {
        /// <summary>
        /// Retrieves information from the Revit document based on the BoqPhase parameter.
        /// </summary>
        public static List<List<string>> GetRevitInfo()
        {
            // Set the static Doc property once for all RvtObjGroup-derived instances
            
            List<List<string>> GlobalBoq = new List<List<string>>();

            // Electrical categories to be exported
            string[] BicList =
            {
                "OST_ElectricalEquipment",
                "OST_ElectricalFixtures",
                "OST_DataDevices",
                "OST_LightingFixtures",
                "OST_LightingDevices",
                "OST_GenericModel",
                "OST_NurseCallDevices",
                "OST_FireAlarmDevices",
            };

            List<List<string>> BoqList = new List<List<string>>();
            foreach (string Bic in BicList)
            {
                var BoqObject = new ElectricalObjects(Bic);
                List<List<string>> BoqStringList = BoqObject.GetBoq();
                if (BoqStringList != null && BoqStringList.Count > 0)
                {
                    foreach (List<string> row in BoqStringList)
                    {
                        GlobalBoq.Add(row);
                    }
                    ;
                }
            }
            ;

            // Cable trays
            CableTrays CableTrays = new CableTrays();
            List<List<string>> CableTraysList = CableTrays.GetBoq();
            if (CableTraysList != null) { GlobalBoq.AddRange(CableTraysList); }
            ;


            var CableTrayFittings = new CableTrayFittings();
            List<List<string>> CableTrayFittingsList = CableTrayFittings.GetBoq();
            if (CableTrayFittingsList != null) { GlobalBoq.AddRange(CableTrayFittingsList); }
            ;


            //Ducts and duct fittings
            Ducts Ducts = new Ducts();
            List<List<string>> DuctsList = Ducts.GetBoq();
            if (DuctsList != null) { GlobalBoq.AddRange(DuctsList); }
            ;

            var DuctFittings = new DuctFittings();
            List<List<string>> DuctFittingsList = DuctFittings.GetBoq();
            if (DuctFittingsList != null) { GlobalBoq.AddRange(DuctFittingsList); }
            ;

            // Conduits
            Conduits Conduits = new Conduits();
            List<List<string>> ConduitsList = Conduits.GetBoq();
            if (ConduitsList != null) { GlobalBoq.AddRange(ConduitsList); }
            ;

            ConduitFittings ConduitFittings = new ConduitFittings();
            List<List<string>> ConduitFittingsList = ConduitFittings.GetBoq();
            if (ConduitFittingsList != null) { GlobalBoq.AddRange(ConduitFittingsList); };

            // Additional equipmend and works
            AdditionalElements AdditionalElements = new AdditionalElements ();
            List<List<string>> AdditionalElementsList = AdditionalElements.GetBoq();
            if (AdditionalElementsList != null) { GlobalBoq.AddRange(AdditionalElementsList); };

            // Cable BOQ
            RevitCircuits Circuits = new RevitCircuits();
            List<List<string>> CableBoq = Circuits.GetBoq();
            if (CableBoq != null) { GlobalBoq.AddRange(CableBoq); };

            return GlobalBoq;
        }

        /// <summary>
        /// Retrieves information from the Revit document based on the Cable Type
        /// </summary>
        public static List<List<string>> GetCableJournal()
        {
            RevitCircuits circuits = new RevitCircuits();
            List<List<string>> cableJournal = circuits.CreateCableJournal();
            return cableJournal;
        }

    }
}