#region Namespaces
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using static CalculateEstimatedLoad.CableInfo;
using static ElementGetter.Parameters;
using static ElementGetter.Electrical;
#endregion

namespace CalculateEstimatedLoad

{
    internal partial class ElSysCalculator
    {
        /// <summary>
        /// Calculate voltage dorp from board to consumer
        /// </summary>
        public void CalculateVoltageDrop()
        // ============== Voltage Drop Local ==============
        // EXAMPLE of caclulations
        // SEE: http://www.electricalaxis.com/2015/03/how-to-calculate-voltage-drop-of.html
        // SEE: https://www.electrical4u.com/voltage-drop-calculation/
        // find voltage drop to the next device.

        {
            List<double> pointCurrents = currentsAtPoints(),
                         pointLength = getPointLength(),
                         cableInfo = new List<double>();

            double cableZ = 0;
            try
            {
                string cableType = RvtElSys.WireType.Name;
                string cableSize = RvtElSys.WireSizeString;
                string wireTypeString = $"{cableType} {cableSize}";
                cableInfo = GetCableInfo(wireTypeString);
                double cableR = cableInfo[0];
                double cableX = cableInfo[1];
                double cosPhi = Math.Round(RvtElSys.PowerFactor, 3);
                double sinPhi = Math.Sin(Math.Acos(cosPhi));
                cableZ = (cableR * cosPhi + cableX * sinPhi);
            }
            catch (Exception ex)
            {
                long elSysId = RvtElSys.Id.Value;
                string errMsg = ex.Message;
                string errString = $"No cable found. Check circuit. ID: {elSysId}\n{errMsg}";
                // TODO: Log the error, that cable was not found
                // TaskDialog.Show("Error", errString);
            }

            // calculate voltage drop for the system by calulating VD in all the points and sum result
            double sysVoltage;
            List<double> multiplier = new List<double>();
            if ( RvtElSys.PolesNumber == 1)
            {
                multiplier = Enumerable.Repeat(2.0, pointCurrents.Count).ToList();
                sysVoltage = 230.0;
            }
            else
            {
                multiplier = Enumerable.Repeat(Math.Sqrt(3), pointCurrents.Count).ToList();
                sysVoltage = 400.0;
            }

            var zippedList = pointCurrents.Zip(pointLength, (a, b) => new { A = a, B = b })
                .Zip(multiplier, (ab, c) => new { AB = ab, C = c })
                .Select(item => item.AB.A * item.AB.B * cableZ * item.C);

            double sum = zippedList.Sum();
            double vdInPercent = sum * 100 / sysVoltage;
            ValuesToSet.Add("CP_Voltage Drop", vdInPercent);
            return;
        }

        public static void CalculateOverallVD(ref List<ElSysCalculator> elSysList)
        {
            foreach (ElSysCalculator elSys in elSysList)
            {
                // Check if voltage drop is allready calculated for the system
                if (elSys.ValuesToSet.ContainsKey("CP_Voltage Drop Overall")) { continue; };

                try
                {
                    double circuitVD = GetCircuitOverallVD(ref elSysList, elSys);
                }
                catch (Exception ex)
                {
                    long circuitId = elSys.RvtElSys.Id.Value;
                    TaskDialog.Show("Error", $"Overall caltulation failed. {ex.Message}i. Check system{circuitId}");
                    throw;
                }
            };

            // convert double value of voltage drop to string
            foreach (ElSysCalculator elSys in elSysList)
            {
                elSys.ValuesToSet["CP_Voltage Drop"] = $"{(double)elSys.ValuesToSet["CP_Voltage Drop"]:F2}";
                elSys.ValuesToSet["CP_Voltage Drop Overall"] = $"{(double)elSys.ValuesToSet["CP_Voltage Drop Overall"]:F2}";
            }
            return;
        }

        #region Private Methods
        private List<double> currentsAtPoints()
        {
            int sysElements = RvtElSys.Elements.Size;
            double estCurrent = (double)ValuesToSet["E_EstCurrent"];
            List<double> results = Enumerable.Range(1, sysElements).Reverse()
                .Select(i => (estCurrent / (double)sysElements * i))
                .ToList();
            return results;
        }

        private bool checkIsLocationPoint(XYZ point, List<XYZ> instPoints)
        {
            foreach (XYZ instPoint in instPoints)
            {
                double dist = point.DistanceTo(instPoint);
                if (dist < 0.01)
                {
                    return true;
                }
            }
            return false;
        }

        private List<double> getPointLength()
        {
            List<XYZ> circuitPath = RvtElSys.GetCircuitPath().Cast<XYZ>().ToList();
            if (circuitPath.Count == 0)
                return new List<double> { 0 };
            List<XYZ> instPointList = new List<XYZ>();
            foreach (FamilyInstance elem in RvtElSys.Elements)
            {
                Location loc = elem.Location;
                if(loc is LocationPoint pnt)
                {
                    instPointList.Add((XYZ)pnt.Point);
                }
            }

            // Snap each instance point to the nearest point on the circuit path
            List<XYZ> instPointOnPath = new List<XYZ>();
            foreach (XYZ instPoint in instPointList)
            {
                XYZ nearest = circuitPath
                    .OrderBy(p => p.DistanceTo(instPoint))
                    .First();

                instPointOnPath.Add(nearest);
            }

            double currentLength = 0.0;
            List<double> outLength = new List<double>();
            int pointsInPath = circuitPath.Count;
            int elemsInCircuit = instPointOnPath.Count;
            for (int i = 0; i < pointsInPath; i++)
            {
                // Single element length = circit Length
                if (elemsInCircuit == 1)
                {
                    outLength.Add(RvtElSys.Length);
                    break;
                }
                // the last point - do nothing
                else if (i == pointsInPath - 1)
                {
                    break;
                }

                else
                {
                    XYZ currentPoint = circuitPath[i];
                    XYZ nextPoint = circuitPath[i + 1];
                    currentLength += currentPoint.DistanceTo(nextPoint);

                    // check if the point is Location point of instance
                    bool isLocPnt = checkIsLocationPoint(nextPoint, instPointOnPath);
                    if (isLocPnt == true)
                    {
                        outLength.Add(currentLength);
                        currentLength = 0.0;
                    }
                }
            }

            // Change length to kilometers is needed
            outLength = [.. outLength.Select(static ft => GetMmByFt(ft) / 1000000)];
            return outLength;
        }

        private static double GetCircuitOverallVD(ref List<ElSysCalculator> allSys, ElSysCalculator currentSys)
        {
            // Check if upper panel do NOT exists
            double currentVD = (double)currentSys.ValuesToSet["CP_Voltage Drop"];
            double upperVd = 0.0;
            ElementId sysPanId = currentSys.RvtElSys.BaseEquipment.Id;
            FamilyInstance sysPanel = doc.GetElement(sysPanId) as FamilyInstance;

            if (sysPanel == null)
            {
                // that means, that there are no more upper systems
                // but value is valid and execution need to be stopped
                // that's why method will return current value as overall value
                currentSys.ValuesToSet.Add("CP_Voltage Drop Overall", currentVD);
                return currentVD;
            }

            ElectricalSystem upperSystem = GetPanelSystems(sysPanel).Item1;

            if (upperSystem == null)
            {
                // if no upper system
                currentSys.ValuesToSet.Add("CP_Voltage Drop Overall", currentVD);
                return currentVD;
            }

            // find upper CalcSystem in the list
            ElSysCalculator upperCalc = allSys.FirstOrDefault(calc =>
                upperSystem.Id == calc.RvtElSys.Id
            );


            if (upperCalc == null)
            {
                currentSys.ValuesToSet.Add("CP_Voltage Drop Overall", currentVD);
                return currentVD;
            }

            // Chec if circuit is of correct voltage
            double sysVoltage = upperCalc.RvtElSys.Voltage;
            ForgeTypeId display_units = doc.GetUnits().GetFormatOptions(SpecTypeId.ElectricalPotential).GetUnitTypeId();
            double is230V = UnitUtils.ConvertToInternalUnits(230, display_units);
            double is400V = UnitUtils.ConvertToInternalUnits(400, display_units);
            if (sysVoltage != is230V && sysVoltage != is400V)
            {
                currentSys.ValuesToSet.Add("CP_Voltage Drop Overall", currentVD);
                return currentVD;
            }

            // if Overall upper parameter allready calculated
            if (upperCalc.ValuesToSet.ContainsKey("CP_Voltage Drop Overall"))
            {
                upperVd = (double)upperCalc.ValuesToSet["CP_Voltage Drop Overall"];
                currentSys.ValuesToSet.Add("CP_Voltage Drop Overall", currentVD + upperVd);
                return currentVD + upperVd;
            }
            // else upper parameter NOT calculated - start recursion
            else
            {
                upperVd = GetCircuitOverallVD(ref allSys, upperCalc);
                currentSys.ValuesToSet.Add("CP_Voltage Drop Overall", currentVD + upperVd);
                return currentVD + upperVd;
            }
        }
        #endregion
    }
}