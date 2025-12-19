#region Namespaces
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using ChangeSysPath.ViewModel;
using ChangeSysPathWindow;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
#endregion

namespace ChangeSysPath
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class Command : IExternalCommand
    {
        // Store window properties for reuse after Select
        private double _savedWidth;
        private double _savedHeight;
        private double _savedLeft;
        private double _savedTop;
        private WindowState _savedWindowState;
        private MainWindowViewModel _savedViewModelState;

        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            try
            {
                Document doc = commandData.Application.ActiveUIDocument.Document;
                UIDocument uidoc = commandData.Application.ActiveUIDocument;
                bool shouldReopen = true; // Controls loop-like behavior for Select

                // Initialize default window properties if no saved state exists
                if (_savedWidth == 0 || _savedHeight == 0)
                {
                    _savedWidth = 400; // Default width
                    _savedHeight = 350; // Default height
                    _savedLeft = (SystemParameters.PrimaryScreenWidth - _savedWidth) / 2; // Center horizontally
                    _savedTop = (SystemParameters.PrimaryScreenHeight - _savedHeight) / 2; // Center vertically
                    _savedWindowState = WindowState.Normal;
                }

                while (shouldReopen)
                {
                    MainWindow window = new MainWindow();
                    // Apply saved window properties
                    window.Width = _savedWidth;
                    window.Height = _savedHeight;
                    window.Left = _savedLeft;
                    window.Top = _savedTop;
                    window.WindowState = _savedWindowState;

                    // Apply or load initial ViewModel settings
                    var vm = (MainWindowViewModel)window.DataContext;
                    if (_savedViewModelState != null)
                    {
                        // Restore saved ViewModel state (e.g., after Select)
                        vm.IsSingleObjectEnabled = _savedViewModelState.IsSingleObjectEnabled;
                        vm.CalculateAll = _savedViewModelState.CalculateAll;
                        vm.ElementId = _savedViewModelState.ElementId;
                        vm.SetTrayParams = _savedViewModelState.SetTrayParams;
                        vm.CheckHealth = _savedViewModelState.CheckHealth;
                        vm.SetAllPath = _savedViewModelState.SetAllPath;
                        vm.OkWasPressed = false; // Reset for new interaction
                        vm.SelectWasPressed = false; // Reset for new interaction
                    }
                    else
                    {
                        // Initial settings if no saved state (first run)
                        WindowSettings.GetSettings(window); // Assuming this sets initial ViewModel state
                        if (vm.ElementId == null) // Fallback if WindowSettings doesn't set values
                        {
                            vm.IsSingleObjectEnabled = "1";
                            vm.CalculateAll = "0";
                            vm.ElementId = "ElementID";
                            vm.SetTrayParams = "0";
                            vm.CheckHealth = "0";
                            vm.SetAllPath = "0";
                        }
                    }

                    // Show the window as a modal dialog (blocks Revit UI until closed)
                    bool? dialogResult = window.ShowDialog();

                    // Save window properties (size, location, state) for potential reopen
                    if (window.WindowState == WindowState.Normal)
                    {
                        _savedWidth = window.Width;
                        _savedHeight = window.Height;
                        _savedLeft = window.Left;
                        _savedTop = window.Top;
                    }
                    else
                    {
                        // Use RestoreBounds for Maximized/Minimized state to preserve normal size
                        _savedWidth = window.RestoreBounds.Width;
                        _savedHeight = window.RestoreBounds.Height;
                        _savedLeft = window.RestoreBounds.Left;
                        _savedTop = window.RestoreBounds.Top;
                    }
                    _savedWindowState = window.WindowState;

                    // Handle the result based on ViewModel state
                    if (vm.OkWasPressed)
                    {
                        // OK pressed: Save settings and start main logic
                        _savedViewModelState = new MainWindowViewModel
                        {
                            IsSingleObjectEnabled = vm.IsSingleObjectEnabled,
                            CalculateAll = vm.CalculateAll,
                            ElementId = vm.ElementId,
                            SetTrayParams = vm.SetTrayParams,
                            CheckHealth = vm.CheckHealth,
                            SetAllPath = vm.SetAllPath
                        };
                        WindowSettings.SaveSettings(window); // Save settings including size/location if handled by WindowSettings
                        shouldReopen = false; // Stop loop, proceed to main logic

                        // Main logic
                        // Add your main logic here as needed
                        // Example placeholder for main logic
                        TaskDialog.Show("Main Logic", "Main logic executed after OK.");
                    }
                    else if (vm.SelectWasPressed)
                    {
                        // Select pressed: Save settings, perform object selection, then reopen window
                        _savedViewModelState = new MainWindowViewModel
                        {
                            IsSingleObjectEnabled = vm.IsSingleObjectEnabled,
                            CalculateAll = vm.CalculateAll,
                            SetTrayParams = vm.SetTrayParams,
                            CheckHealth = vm.CheckHealth,
                            SetAllPath = vm.SetAllPath
                        };
                        WindowSettings.SaveSettings(window); // Save settings including size/location if handled by WindowSettings
                        shouldReopen = true; // Continue loop, reopen after selection

                        // Perform object selection in Revit
                        PerformObjectSelection(uidoc); // Placeholder for selection logic
                    }
                    else
                    {
                        // Cancel pressed (assuming !OkWasPressed && !SelectWasPressed): Close without saving
                        shouldReopen = false; // Stop loop, exit without saving
                        // Explicitly do NOT call WindowSettings.SaveSettings(window)
                    }
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Error", $"An error occurred: {ex.Message}");
                message = ex.Message;
                return Result.Failed;
            }
        }

        // Placeholder method for object selection in Revit after Select is pressed
        private void PerformObjectSelection(UIDocument uidoc)
        {
            try
            {
                Autodesk.Revit.UI.Selection.Selection selection = uidoc.Selection;
                // Clear any existing selection
                selection.SetElementIds(new System.Collections.Generic.List<ElementId>());

                TaskDialog.Show("Select Object", "Please select an object in Revit.");
                // Reference selectedRef = selection.PickObject(Autodesk.Revit.UI.Selection.ObjectType.Element, "Select an element");
                // if (selectedRef != null) { Update _savedViewModelState.ElementId with selected element ID }

                // For now, simulate selection by resetting ElementId (as in prior logic)
                if (_savedViewModelState != null)
                {
                    _savedViewModelState.ElementId = "SelectWasPressed"; // Update as needed after real selection
                }
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Selection Error", $"Failed to perform selection: {ex.Message}");
            }
        }
    }
}