using System.Windows;

namespace ChangeSysPathWindow
{
    public partial class App : Application
    {
        private MainWindowViewModel _savedViewModelState;
        private MainWindow _currentWindow;
        private bool _shouldReopen = true; // Controls the loop-like behavior until Cancel
        // Store window properties for copying to new window
        private double _savedWidth;
        private double _savedHeight;
        private double _savedLeft;
        private double _savedTop;
        private WindowState _savedWindowState;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            // Prevent app from closing automatically when window is closed (for testing or potential reopen)
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // Initialize and show the first window
            CreateAndShowWindow();
        }

        private void CreateAndShowWindow()
        {
            // Save properties of the old window before closing it
            if (_currentWindow != null)
            {
                // Only save if the window is in a valid state (not minimized if it affects size/position)
                if (_currentWindow.WindowState == WindowState.Normal)
                {
                    _savedWidth = _currentWindow.Width;
                    _savedHeight = _currentWindow.Height;
                    _savedLeft = _currentWindow.Left;
                    _savedTop = _currentWindow.Top;
                }
                else
                {
                    // If maximized or minimized, preserve the state but keep previous size/position if available
                    if (_savedWidth == 0 || _savedHeight == 0)
                    {
                        _savedWidth = _currentWindow.RestoreBounds.Width;
                        _savedHeight = _currentWindow.RestoreBounds.Height;
                        _savedLeft = _currentWindow.RestoreBounds.Left;
                        _savedTop = _currentWindow.RestoreBounds.Top;
                    }
                }
                _savedWindowState = _currentWindow.WindowState;

                // Close the old window and clean up
                _currentWindow.Closed -= Window_Closed; // Unsubscribe to avoid duplicate handlers
                _currentWindow.Close();
            }

            var mainWindow = new MainWindow();
            var vm = (MainWindowViewModel)mainWindow.DataContext;
            // Set initial values or restore from saved state if available
            if (_savedViewModelState == null)
            {
                vm.IsSingleObjectEnabled = "1";
                vm.CalculateAll = "0";
                vm.ElementId = "777";
                vm.SetTrayParams = "1";
                vm.CheckHealth = "0";
                vm.SetAllPath = "1";
                // Default window properties on first launch (can be adjusted as needed)
                if (_savedWidth == 0 || _savedHeight == 0)
                {
                    //_savedWidth = 800; // Default width
                    //_savedHeight = 600; // Default height
                    _savedLeft = (SystemParameters.PrimaryScreenWidth - _savedWidth) / 2; // Center horizontally
                    _savedTop = (SystemParameters.PrimaryScreenHeight - _savedHeight) / 2; // Center vertically
                    _savedWindowState = WindowState.Normal;
                }
            }
            else
            {
                vm.IsSingleObjectEnabled = _savedViewModelState.IsSingleObjectEnabled;
                vm.CalculateAll = _savedViewModelState.CalculateAll;
                vm.ElementId = _savedViewModelState.ElementId; // Will be "SelectWasPressed" if Select triggered closure
                vm.SetTrayParams = _savedViewModelState.SetTrayParams;
                vm.CheckHealth = _savedViewModelState.CheckHealth;
                vm.SetAllPath = _savedViewModelState.SetAllPath;
                vm.OkWasPressed = false; // Reset for new interaction
                vm.SelectWasPressed = false; // Reset for new interaction
            }

            // Apply saved window properties to the new window
            mainWindow.Width = _savedWidth;
            mainWindow.Height = _savedHeight;
            mainWindow.Left = _savedLeft;
            mainWindow.Top = _savedTop;
            mainWindow.WindowState = _savedWindowState;

            mainWindow.Show();

            // Store reference to current window and attach event handler
            _currentWindow = mainWindow;
            _currentWindow.Closed += Window_Closed;
        }

        private void Window_Closed(object sender, System.EventArgs args)
        {
            // Get the ViewModel from the closed window
            var vm = (MainWindowViewModel)_currentWindow.DataContext;

            // Save state for potential reopen or logging
            _savedViewModelState = new MainWindowViewModel
            {
                IsSingleObjectEnabled = vm.IsSingleObjectEnabled,
                CalculateAll = vm.CalculateAll,
                ElementId = vm.ElementId,
                SetTrayParams = vm.SetTrayParams,
                CheckHealth = vm.CheckHealth,
                SetAllPath = vm.SetAllPath,
                OkWasPressed = vm.OkWasPressed,
                SelectWasPressed = vm.SelectWasPressed
            };

            // If Select was pressed, update ElementId for the next window
            if (vm.SelectWasPressed)
            {
                _savedViewModelState.ElementId = "SelectWasPressed"; // Reset ElementId for reopen
            }

            // Handle OK press (capture state and stop reopening)
            if (vm.OkWasPressed)
            {
                string CalculateAll = vm.CalculateAll;
                string ElementIdString = vm.ElementId;
                string SetTrayParams = vm.SetTrayParams;
                string CheckHealth = vm.CheckHealth;
                string SetAllPath = vm.SetAllPath;
                _shouldReopen = false; // Stop the loop on OK
            }
            // If Cancel was pressed (assuming Cancel means !OkWasPressed and !SelectWasPressed), stop reopening
            else if (!vm.OkWasPressed && !vm.SelectWasPressed)
            {
                _shouldReopen = false; // Stop the loop on Cancel
            }
            // If Select was pressed, keep reopening (part of the loop)
            else if (vm.SelectWasPressed)
            {
                _shouldReopen = true; // Continue the loop on Select
            }

            // Reopen window only if shouldReopen is true (simulating loop until Cancel)
            if (_shouldReopen)
            {
                CreateAndShowWindow();
            }
            else
            {
                // Explicitly shutdown the application when loop ends (OK or Cancel)
                Shutdown();
            }
        }
    }
}