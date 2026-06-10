using System.Windows;
using SimpleSuperbIN_472.ViewModel;

namespace SimpleSuperbIN_472.View
{
    public partial class AdminStartupOptionWindow : Window
    {
        public AdminStartupOptionWindow(MainWindowViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }

        private void DefaultStart_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm && vm.IsStartupOptionEditable)
            {
                vm.SaveStartupFeatureOptions();
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm && !vm.IsStartupOptionEditable)
            {
                DialogResult = true;
                Close();
                return;
            }

            DialogResult = false;
            Close();
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm)
            {
                foreach (var option in vm.StartupFeatureOptions)
                    option.IsEnabled = option.IsAvailable;
            }
        }

        private void SelectNone_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm)
            {
                foreach (var option in vm.StartupFeatureOptions)
                    option.IsEnabled = false;
            }
        }
    }
}