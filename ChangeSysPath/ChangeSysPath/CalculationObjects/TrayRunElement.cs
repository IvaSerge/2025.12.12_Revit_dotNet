using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ElementGetter;

namespace ChangeSysPath.CalculationObjects
{
    internal class TrayRunElement
    {
        public Element TrayElement { get; private set; }
        public ElementId TrayId { get; private set; }

        public HashSet<ElectricalSystem> SystemsInTray { get; private set; }

        public Dictionary<string, ValueTuple<string, string>> ParametersToSet { get; private set; }

        public TrayRunElement(Element trayElement)
        {
            this.TrayElement = trayElement;
            this.TrayId = TrayElement.Id;
            this.SystemsInTray = new HashSet<ElectricalSystem>();
            this.ParametersToSet = new Dictionary<string, (string, string)>();
        }

        public void GetTrayFill ()
        {

        }
        public void GetTrayWeight ()
        {

        }

        public void SetTrayParameters()
        {

        }

        private void setEmptyParameterValues()
        {
        }
    }
}
