using System.ComponentModel;
using System.Windows.Input;

namespace ChangeSysPathWindow
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private bool _calculateAllBool;
        private bool _setTrayParamsBool;
        private bool _setAllPathBool;
        private bool _checkHealthBool;
        private string _isSingleObjectEnabled = "0"; // For SingleObjectControl RadioButton state
        private string _elementId = string.Empty; // For SingleObjectControl TextBox input

        public bool OkWasPressed { get; private set; }

        public string CalculateAll
        {
            get => _calculateAllBool ? "1" : "0";
            set
            {
                _calculateAllBool = (value == "1");
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CalculateAll)));
            }
        }

        public string SetTrayParams
        {
            get => _setTrayParamsBool ? "1" : "0";
            set
            {
                _setTrayParamsBool = (value == "1");
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SetTrayParams)));
            }
        }

        public string SetAllPath
        {
            get => _setAllPathBool ? "1" : "0";
            set
            {
                _setAllPathBool = (value == "1");
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SetAllPath)));
            }
        }

        public string CheckHealth
        {
            get => _checkHealthBool ? "1" : "0";
            set
            {
                _checkHealthBool = (value == "1");
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CheckHealth)));
            }
        }

        public string IsSingleObjectEnabled
        {
            get => _isSingleObjectEnabled;
            set
            {
                _isSingleObjectEnabled = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSingleObjectEnabled)));
            }
        }

        public string ElementId
        {
            get => _elementId;
            set
            {
                _elementId = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ElementId)));
            }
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