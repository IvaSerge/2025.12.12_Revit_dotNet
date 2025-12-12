using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChangeSysPathWindow
{
    public partial class OkCancelControl : UserControl
    {
        public static readonly DependencyProperty OkCommandProperty =
            DependencyProperty.Register("OkCommand", typeof(ICommand), typeof(OkCancelControl), new PropertyMetadata(null));

        public static readonly DependencyProperty CancelCommandProperty =
            DependencyProperty.Register("CancelCommand", typeof(ICommand), typeof(OkCancelControl), new PropertyMetadata(null));

        public ICommand OkCommand
        {
            get { return (ICommand)GetValue(OkCommandProperty); }
            set { SetValue(OkCommandProperty, value); }
        }

        public ICommand CancelCommand
        {
            get { return (ICommand)GetValue(CancelCommandProperty); }
            set { SetValue(CancelCommandProperty, value); }
        }

        public OkCancelControl()
        {
            InitializeComponent();
        }
    }
}