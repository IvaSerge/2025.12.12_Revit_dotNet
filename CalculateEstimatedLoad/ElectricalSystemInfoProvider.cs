using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using System;
using System.Collections.Generic;
using System.Linq;
using static ElementGetter.ExtendedCollector;
using static ElementGetter.Parameters;
using static ElementGetter.Electrical;

namespace CalculateEstimatedLoad
{
    internal static class ElectricalSystemInfoProvider

    {
        internal static DistributionSysType GetDistributionalSystem(ref Document doc)
        {
            // We need EU standard voltage system
            // 400V 3phase, but 230V still needed
            FilteredElementCollector collector = new FilteredElementCollector(doc);
            DistributionSysType outSysType = collector
                .OfClass(typeof(DistributionSysType))
                .Cast<DistributionSysType>()
                .FirstOrDefault(sysType =>
                 sysType.ElectricalPhase == Autodesk.Revit.DB.Electrical.ElectricalPhase.ThreePhase
                 && Math.Round(sysType.VoltageLineToLine.MaxValue) == 400.0
                 && sysType.VoltageLineToGround != null
                 && Math.Round(sysType.VoltageLineToGround.MaxValue) == 230.0
                 ) 
                
            ?? throw new ArgumentNullException(nameof(DistributionSysType), "Element not found");

            return outSysType;
        }

        internal static FamilySymbol GetTestBoardSymbol(ref Document doc)
        {
            //TODO: refactor with parameter value provider
            FilteredElementCollector collector = new FilteredElementCollector(doc);
            FamilySymbol panelSymbols = collector
                .OfCategory(BuiltInCategory.OST_ElectricalEquipment)
                .WhereElementIsElementType()
                .Cast<FamilySymbol>()
                .FirstOrDefault(euPanel =>
                {
                   Parameter voltageParameter = euPanel.get_Parameter(BuiltInParameter.ELECTICAL_EQUIP_VOLTAGE);
                     
                    // Check if the parameter exists and the value string contains "400"
                    return voltageParameter != null &&
                         voltageParameter.AsValueString()?.Contains("400") == true;
               });
            //TODO: Check if panel not found
            return panelSymbols;
        } 
        internal static IEnumerable<ElectricalSystem> GetAllElSys(Document doc)
        {
            // Only electrical circuits are needed
            // Electrical system type code is "6"
            // And circuits whith voltage 400 or 230 will be tested
            // I cant'f found ForceTypeId for voltage. So the voltage values are hardcoded
            // TODO: Forge type is SpecTypeId.ElectricalPotential. Method can be updated

            BuiltInParameter testParam = GetBip("RBS_ELEC_CIRCUIT_TYPE");
            ElementId testParamId = new ElementId(testParam);
            ParameterValueProvider pvp = new ParameterValueProvider(testParamId);
            FilterIntegerRule intRule = new FilterIntegerRule(pvp, new FilterNumericEquals(), 6);
            ElementParameterFilter filterSysType = new ElementParameterFilter(intRule);

            FilteredElementCollector collector = new FilteredElementCollector(doc);
            IEnumerable<ElectricalSystem> allCircuits = collector
                .OfCategory(BuiltInCategory.OST_ElectricalCircuit)
                .WhereElementIsNotElementType()
                .WherePasses(filterSysType)
                .Cast<ElectricalSystem>()
                .Where(circuit =>
                WorksharingUtils.GetCheckoutStatus(doc, circuit.Id) != CheckoutStatus.OwnedByOtherUser
                && circuit.SystemType == ElectricalSystemType.PowerCircuit
                && ((int)Math.Round(circuit.Voltage) == 4306 || (int)Math.Round(circuit.Voltage) == 2476)
                && circuit.BaseEquipment != null
                );

            return allCircuits;
        }
        internal static IEnumerable<ElectricalSystem> GetAllUpperSys(Document doc, ElectricalSystem currentSys)
        {
            List<ElectricalSystem> outList = new List<ElectricalSystem>();

            outList.Add(currentSys);
            bool continueSearch = true;
            while (continueSearch == true)
            {
                // Find system panel
                ElementId sysPanId = currentSys.BaseEquipment.Id;
                FamilyInstance sysPanel = doc.GetElement(sysPanId) as FamilyInstance;
                if (sysPanel == null)
                {
                    break;
                }
 
                ElectricalSystem upperSystem = GetPanelSystems(sysPanel).Item1;
                if (upperSystem == null)
                {
                    break;
                }

                // check if the voltage is 400 or 230
                ForgeTypeId display_units = doc.GetUnits().GetFormatOptions(SpecTypeId.ElectricalPotential).GetUnitTypeId();
                double is230V = UnitUtils.ConvertToInternalUnits(230, display_units);
                double is400V = UnitUtils.ConvertToInternalUnits(400, display_units);
                if (upperSystem.Voltage!= is230V && upperSystem.Voltage != is400V)
                {
                    break;
                }

                outList.Add(upperSystem);
                currentSys = upperSystem;

            }
            
            IEnumerable<ElectricalSystem> finalList = outList;
            return finalList;
        }
    }
    
}
