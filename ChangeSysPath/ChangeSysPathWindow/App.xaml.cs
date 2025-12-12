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
                    string boqNumber = vm.CalculateAll;
                    string boqRevision = vm.ElementId;
                    string revitSeqNumber = vm.SetTrayParams;
                    string revitBoqPhase = vm.SetAllPath;
                }
            };
        }
    }
}
