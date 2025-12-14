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
            vm.IsSingleObjectEnabled = "1";
            vm.CalculateAll = "0";
            vm.ElementId = "777";
            vm.SetTrayParams = "1";
            vm.CheckHealth = "0";
            vm.SetAllPath = "1";
            mainWindow.Show();

            mainWindow.Closed += (s, args) =>
            {
                if (vm.OkWasPressed)
                {
                    string CalculateAll = vm.CalculateAll;
                    string ElementIdString = vm.ElementId;
                    string SetTrayParams = vm.SetTrayParams;
                    string CheckHealth = vm.CheckHealth;
                    string SetAllPath = vm.SetAllPath;
                }
            };
        }
    }
}
