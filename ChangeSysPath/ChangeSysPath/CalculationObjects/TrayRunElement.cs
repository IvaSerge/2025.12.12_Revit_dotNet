using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ElementGetter;

namespace ChangeSysPath.CalculationObjects
{
    internal class TrayRunElement
    {
        public Element TrayElement { get; private set; }
        public ElementId TrayId { get; private set; }
        public List<ElectricalSystem> SystemsInTray = new List<ElectricalSystem>();

        public Dictionary<string, ValueTuple<string, string>> ParametersToSet { get; set; }

        public TrayRunElement(Element trayElement)
        {
            this.TrayElement = trayElement;
            this.TrayId = TrayElement.Id;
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
