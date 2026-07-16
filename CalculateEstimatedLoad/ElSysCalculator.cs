using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using static ElementGetter.Parameters;
using static ElementGetter.Electrical;


namespace CalculateEstimatedLoad

{
    internal partial class ElSysCalculator
    {
        public ElectricalSystem RvtElSys { get; set; }

        #pragma warning disable IDE1006 // Naming Styles
        public static Document doc { get; set; }
        #pragma warning restore IDE1006 // Naming Styles
    
        public static FamilyInstance TESTBOARD { get; set; }

        public static Category boardCategory;

        public bool IsDistributional { get; private set; }

        public Dictionary<string, object> ValuesToSet { get; set; }

        public ElSysCalculator(ElectricalSystem rvtElSys)
        {
            // Initialize the instance variable with the provided rvtElSys
            this.RvtElSys = rvtElSys;
            this.CheckDistributional();
        }


        /// <summary>
        /// Checks if the ciruit is distribuitonal or branch.
        /// Means that for brhanch circuits Demand Factor is allways == 1
        /// For Distributional circuits Demand Factor to be calculated.
        /// </summary>
        private void CheckDistributional()
        {
            ElementSet sysElements = RvtElSys.Elements;

            IsDistributional = sysElements
                .OfType<FamilyInstance>()
                .Any(element => element.Category.Id == boardCategory.Id
                   && !(element.Symbol.Name.ToLower().Contains("quasi")
                        || element.Symbol.FamilyName.ToLower().Contains("quasi")));
        }

        /// <summary>
        /// Creates dictionary of pairs: parameter name set and value to set
        /// </summary>
        public void ParametersToSet()
        {
            List<string> paramNames = new List<string>
        {
            "E_DemandFactor",
            "Demand Factor",
            "E_TotalInstalledLoad",
            "E_TotalEstLoad",
            "E_EstCurrent"
        };

            double ApparentLoad = this.RvtElSys.ApparentLoad;
            double toSet_DemandFactor = 1.0;
            double toSet_TotalInsLoad = ApparentLoad;
            double toSet_TotalEstLoad = ApparentLoad;
            double toSet_ApparCurrent = Math.Round
                (UnitUtils.ConvertFromInternalUnits(
                    this.RvtElSys.ApparentCurrent, UnitTypeId.Amperes),
                1);

            if (IsDistributional)
            {
                List<double> estParamList = GetApparentParameters();
                toSet_DemandFactor = estParamList[0];
                toSet_TotalEstLoad = estParamList[1];
                toSet_ApparCurrent = estParamList[2];
            }

            List<object> paramValues = new List<object>
            {
                toSet_DemandFactor,
                toSet_DemandFactor,
                toSet_TotalInsLoad,
                toSet_TotalEstLoad,
                toSet_ApparCurrent

            };

            Dictionary<string, object> toSet = paramNames
               .Zip(paramValues, (name, value) => new { Name = name, Value = value })
               .ToDictionary(pair => pair.Name, pair => pair.Value);

            this.ValuesToSet = toSet;
        }

        /// <summary>
        /// Get estimated load of circuit by connecting it to temporar board
        /// </summary>
        private List<double> GetApparentParameters()
        {
            Document localdoc = doc;

            using (SubTransaction subTransaction = new SubTransaction(doc))
            {
                subTransaction.Start();

                // Reconnect system from Main to Test board
                int numOfPoles = RvtElSys.PolesNumber;
                double checkVoltage = RvtElSys.Voltage;
                string panelVoltage = TESTBOARD.get_Parameter(BuiltInParameter.RBS_FAMILY_CONTENT_DISTRIBUTION_SYSTEM).AsValueString();
                RvtElSys.SelectPanel(TESTBOARD);
                doc.Regenerate();

                // Get parameters from the test board
                Parameter rvtDemandFactorParam = TESTBOARD.get_Parameter(
                    BuiltInParameter.RBS_ELEC_PANEL_TOTAL_DEMAND_FACTOR_PARAM);
                double rvtDemandFactor = Math.Round(rvtDemandFactorParam.AsDouble(), 2);
                double rvtTotalEstLoad= TESTBOARD.get_Parameter(
                    BuiltInParameter.RBS_ELEC_PANEL_TOTALESTLOAD_PARAM).AsDouble();
                double LoadInVA= UnitUtils.ConvertFromInternalUnits(
                    rvtTotalEstLoad, UnitTypeId.VoltAmperes);
                double rvtTotalEstCurrent;

                if (numOfPoles == 1)
                {
                    rvtTotalEstCurrent = Math.Round(LoadInVA / 230, 1);
                }
                else
                {
                    rvtTotalEstCurrent = Math.Round(LoadInVA / 400 / Math.Sqrt(3), 1);
                }

                subTransaction.RollBack();

                List<double> outList = new List<double> { rvtDemandFactor, rvtTotalEstLoad, rvtTotalEstCurrent };
                return outList;
            }
        }


        public void SetParameters()
        {
            foreach (var kvp in this.ValuesToSet)
            {
                string paramName = kvp.Key;
                object paramValue = kvp.Value;

                // Convert the object to string safely
                string strValue = Convert.ToString(paramValue); // Handles null as empty string
                SetParamVal(this.RvtElSys, paramName, strValue); // Pass the string version
            }
        }
    }

}
