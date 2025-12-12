using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementGetter
{
    public class Electrical
    {
        public static Tuple<ElectricalSystem, List<ElectricalSystem>> GetPanelSystems(FamilyInstance board)
        {
            if (board == null)
                throw new ArgumentNullException(nameof(board));

            // Get all electrical systems connected to the board
            var allSystems = board.MEPModel.GetElectricalSystems()
                .OfType<ElectricalSystem>()
                .Where(sys => sys.SystemType == ElectricalSystemType.PowerCircuit)
                .ToList();

            // Get assigned (dependent) electrical systems
            var lowSystems = board.MEPModel.GetAssignedElectricalSystems()
                .OfType<ElectricalSystem>()
                .Where(sys => sys.SystemType == ElectricalSystemType.PowerCircuit)
                .ToList();

            if (lowSystems.Any())
            {
                // Get IDs of dependent systems
                var lowSystemIds = lowSystems.Select(sys => sys.Id).ToList();

                // Find main system (not in dependent systems)
                var mainSystemList = allSystems.Where(sys => !lowSystemIds.Contains(sys.Id)).ToList();
                ElectricalSystem mainSystem = mainSystemList.Any() ? mainSystemList[0] : null;

                // Filter dependent systems from all systems
                var dependentSystems = allSystems
                    .Where(sys => lowSystemIds.Contains(sys.Id))
                    .OrderBy(sys => sys.StartSlot)
                    .ToList();

                return new Tuple<ElectricalSystem, List<ElectricalSystem>>(mainSystem, dependentSystems);
            }
            else
            {
                // If no dependent systems, return the first system as main and null for dependent
                return new Tuple<ElectricalSystem, List<ElectricalSystem>>(allSystems.FirstOrDefault(), null);
            }
        }
    }
}