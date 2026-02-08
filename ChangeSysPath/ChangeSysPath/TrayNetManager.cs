using Autodesk.Revit.DB;
using ChangeSysPath.CalculationObjects;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;  // For JsonSerializer (add if targeting old .NET)

namespace ChangeSysPath
{
    internal class TrayNetManager
    {
        // Static constants for immutable data
        private readonly ElementId TraysCategory = new ElementId(BuiltInCategory.OST_CableTray);
        private readonly ElementId FittingCategory = new ElementId(BuiltInCategory.OST_CableTrayFitting);
        private Document _doc;

        // Instance fields for dynamic data
        public Dictionary<long, TrayRunElement> TrayElements { get; private set; }
        private Dictionary<string, TrayNet> _trayNets;
        public List<ElementId> LinesInModel = new List<ElementId>();
        public List<ElSys> ElectricalSystems = new List<ElSys>();

        // Constructor to prevent external instantiation
        public TrayNetManager()
        {
            // Initialize instance fields
            _trayNets = new Dictionary<string, TrayNet>();
            _doc = null; // Will be set when needed
            this.TrayElements = new Dictionary<long, TrayRunElement>();
        }

        // Public properties to access dynamic data
        public Document Doc
        {
            get { return _doc; }
            set { _doc = value; }
        }

        public Dictionary<string, TrayNet> TrayNets
        {
            get { return _trayNets; }
        }

        // Public properties to access constants
        public ElementId TraysCategoryId
        {
            get { return TraysCategory; }
        }

        public ElementId FittingCategoryId
        {
            get { return FittingCategory; }
        }

        // Method to reset or cleanup dynamic data after script execution
        public void Reset()
        {
            _doc = null;
            _trayNets.Clear();
        }
    }


}
