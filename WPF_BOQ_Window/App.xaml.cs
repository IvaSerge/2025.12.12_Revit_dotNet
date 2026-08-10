using System.Windows;

namespace Wpf_MainWindow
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
                    string boqNumber = vm.BoqNumber;
                    string boqRevision = vm.BoqRevision;
                    string revitSeqNumber = vm.RevitSeqNumber;
                    string revitBoqPhase = vm.RevitBoqPhase;
                    string cableSpare = vm.CableSpare;
                    string folderPath = vm.FolderPath;
                }
            };
        }
    }
}