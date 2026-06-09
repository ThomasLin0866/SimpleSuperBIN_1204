using System.Windows;
using SimpleSuperbIN_472.ViewModel;

namespace SimpleSuperbIN_472.View
{
    public partial class AdminStartupOptionWindow : Window
    {
        public AdminStartupOptionWindow()
        {
            InitializeComponent();
        }

        public AdminStartupOptionWindow(MainWindowViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }

        private void DefaultStart_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}