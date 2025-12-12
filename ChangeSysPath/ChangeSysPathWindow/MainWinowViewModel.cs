
using System.ComponentModel;
using System.Windows.Input;

namespace ChangeSysPathWindow
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private string _calculateAll;
        private string _elementId;
        private string _setTrayParams;
        private string _setAllPath;

        public bool OkWasPressed { get; private set; }

        public string CalculateAll
        {
            get => _calculateAll;
            set { _calculateAll = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("CalculateAll")); }
        }

        public string ElementId
        {
            get => _elementId;
            set { _elementId = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("ElementId")); }
        }

        public string SetTrayParams
        {
            get => _setTrayParams;
            set { _setTrayParams = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("SetTrayParams")); }
        }

        public string SetAllPath
        {
            get => _setAllPath;
            set { _setAllPath = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("RevitBoqPhase")); }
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
