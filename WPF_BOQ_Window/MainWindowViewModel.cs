using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace Wpf_MainWindow
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private string _boqNumber;
        private string _boqRevision;
        private string _revitSeqNumber;
        private string _revitBoqPhase;
        private string _folderPath;
        private string _cableSpare;

        public bool OkWasPressed { get; private set; }

        public string BoqNumber
        {
            get => _boqNumber;
            set { _boqNumber = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("BoqNumber")); }
        }

        public string BoqRevision
        {
            get => _boqRevision;
            set { _boqRevision = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("BoqRevision")); }
        }

        public string RevitSeqNumber
        {
            get => _revitSeqNumber;
            set { _revitSeqNumber = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("RevitSeqNumber")); }
        }

        public string RevitBoqPhase
        {
            get => _revitBoqPhase;
            set { _revitBoqPhase = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("RevitBoqPhase")); }
        }
        public string CableSpare
        {
            get => _cableSpare;
            set { _cableSpare = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("CableSpare")); }
        }
        public string FolderPath
        {
            get => _folderPath;
            set { _folderPath = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("FolderPath")); }
        }

        public ICommand OkCommand { get; }
        public ICommand CancelCommand { get; }

        public MainWindowViewModel()
        {
            OkWasPressed = false;
            OkCommand = new RelayCommand(OnOkExecute, CanOkExecute);
            CancelCommand = new RelayCommand(OnCancelExecute, CanCancelExecute);
        }

        private void OnOkExecute(object parameter)
        {
            OkWasPressed = true;
            if (parameter is MainWindow window)
            {
                window.Close();
            }
        }

        private bool CanOkExecute(object parameter) => true;

        private void OnCancelExecute(object parameter)
        {
            OkWasPressed = false;
            if (parameter is MainWindow window)
            {
                window.Close();
            }
        }

        private bool CanCancelExecute(object parameter) => true;

        public event PropertyChangedEventHandler PropertyChanged;
    }
}