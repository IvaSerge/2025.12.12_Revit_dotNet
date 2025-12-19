using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ChangeSysPathWindow
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private bool _calculateAllBool;
        private bool _setTrayParamsBool;
        private bool _setAllPathBool;
        private bool _checkHealthBool;
        private string _isSingleObjectEnabled; // For SingleObjectControl RadioButton state
        private string _elementId; // For SingleObjectControl TextBox input
        private bool _okWasPressed;
        private bool _selectWasPressed;

        // Commands for UI interaction
        public ICommand OkCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand SelectCommand { get; }

        // Propreties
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

        public bool OkWasPressed
        {
            get => _okWasPressed;
            set { _okWasPressed = value; OnPropertyChanged(); }
        }

        public bool SelectWasPressed
        {
            get => _selectWasPressed;
            set { _selectWasPressed = value; OnPropertyChanged(); }
        }

        public MainWindowViewModel()
        {
            IsSingleObjectEnabled = "1"; // Default to SingleObjectControl active
            CalculateAll = "0";
            OkWasPressed = false;
            SelectWasPressed = false;

            // Initialize commands
            OkCommand = new RelayCommand(OnOkExecute, CanOkExecute);
            CancelCommand = new RelayCommand(OnCancelExecute, CanCancelExecute);
            SelectCommand = new RelayCommand(OnSelectExecute, CanSelectExecute);
        }

        // Command implementations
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
            SelectWasPressed = false; // Reset select state on cancel
            if (parameter is MainWindow window)
            {
                window.Close();
            }
        }

        private bool CanCancelExecute(object parameter) => true;

        private void OnSelectExecute(object parameter)
        {
            SelectWasPressed = true;
            if (parameter is MainWindow window)
            {
                window.Close();
            }
        }

        private bool CanSelectExecute(object parameter) => IsSingleObjectEnabled == "1"; // Enable Select only if SingleObjectControl is active

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }



        public event PropertyChangedEventHandler PropertyChanged;
    }
}