using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChangeSysPathWindow
{
    public partial class SingleObjectControl : UserControl
    {
        // Existing Dependency Properties
        public static readonly DependencyProperty ControlTitleProperty =
            DependencyProperty.Register("ControlTitle", typeof(string), typeof(SingleObjectControl),
                new PropertyMetadata(string.Empty));

        public string ControlTitle
        {
            get { return (string)GetValue(ControlTitleProperty); }
            set { SetValue(ControlTitleProperty, value); }
        }

        public static readonly DependencyProperty GroupNameProperty =
            DependencyProperty.Register("GroupName", typeof(string), typeof(SingleObjectControl),
                new PropertyMetadata(string.Empty));

        public string GroupName
        {
            get { return (string)GetValue(GroupNameProperty); }
            set { SetValue(GroupNameProperty, value); }
        }

        public static readonly DependencyProperty IsRBEnabledProperty =
            DependencyProperty.Register("IsRBEnabled", typeof(bool), typeof(SingleObjectControl),
                new PropertyMetadata(false));

        public bool IsRBEnabled
        {
            get { return (bool)GetValue(IsRBEnabledProperty); }
            set { SetValue(IsRBEnabledProperty, value); }
        }

        public static readonly DependencyProperty InputTextProperty =
            DependencyProperty.Register("InputText", typeof(string), typeof(SingleObjectControl),
                new PropertyMetadata(string.Empty));

        public string InputText
        {
            get { return (string)GetValue(InputTextProperty); }
            set { SetValue(InputTextProperty, value); }
        }

        // Routed Event for Select Button Click
        public static readonly RoutedEvent SelectButtonClickedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(SelectButtonClicked),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(SingleObjectControl));

        public event RoutedEventHandler SelectButtonClicked
        {
            add { AddHandler(SelectButtonClickedEvent, value); }
            remove { RemoveHandler(SelectButtonClickedEvent, value); }
        }

        public SingleObjectControl()
        {
            InitializeComponent();
        }

        private void Grid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Activate the RadioButton if it's not already checked
            if (EnableRadioButton.IsChecked != true)
            {
                EnableRadioButton.IsChecked = true;
            }

            // Find the TextBox in the control (assuming it's named 'InputTextBox')
            var inputTextBox = FindName("InputTextBox") as TextBox;
            if (inputTextBox != null)
            {
                // Set focus to the TextBox
                inputTextBox.Focus();
                // Move cursor to the end of the text
                inputTextBox.CaretIndex = inputTextBox.Text.Length;
            }

            // Let the event propagate if needed (though not necessary for this case)
            e.Handled = false;
        }

        private void SelectButton_Click(object sender, RoutedEventArgs e)
        {
            // Raise the custom routed event when the Select button is clicked
            RaiseEvent(new RoutedEventArgs(SelectButtonClickedEvent, this));
        }
    }
}