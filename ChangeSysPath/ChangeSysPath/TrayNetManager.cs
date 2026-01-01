using Autodesk.Revit.DB;
using ChangeSysPath.CalculationObjects;
using System;

namespace ChangeSysPath
{
    internal class TrayNetManager
    {
        // Static field to hold the single instance (lazy initialization)
        private static TrayNetManager _instance = null;

        // Static constants for immutable data
        private static readonly ElementId TraysCategory = new ElementId(BuiltInCategory.OST_CableTray);
        private static readonly ElementId FittingCategory = new ElementId(BuiltInCategory.OST_CableTrayFitting);

        // Instance fields for dynamic data
        private Document _doc;
        private Dictionary<string, TrayNet> _trayNets;

        // Private constructor to prevent external instantiation
        private TrayNetManager()
        {
            // Initialize instance fields
            _trayNets = new Dictionary<string, TrayNet>();
            _doc = null; // Will be set when needed
        }

        // Public static property to access the singleton instance (lazy initialization)
        public static TrayNetManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new TrayNetManager();
                }
                return _instance;
            }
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
        public static ElementId TraysCategoryId
        {
            get { return TraysCategory; }
        }

        public static ElementId FittingCategoryId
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
