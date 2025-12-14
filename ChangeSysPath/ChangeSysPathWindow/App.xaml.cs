using System.Windows;

namespace ChangeSysPathWindow
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var mainWindow = new MainWindow();
            var vm = (MainWindowViewModel)mainWindow.DataContext;
            mainWindow.Show();

            mainWindow.Closed += (s, args) =>
            {
                if (vm.OkWasPressed)
                {
                    string CalculateAll = vm.CalculateAll;
                    string ElementIdString = vm.ElementId;
                    string SetTrayParams = vm.SetTrayParams;
                    string SetAllPath = vm.SetAllPath;
                    string CheckHealth = vm.CheckHealth;
                }
            };
        }
    }
}
