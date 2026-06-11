using System.Windows;
using SimpleSuperbIN_472.ViewModel;

namespace SimpleSuperbIN_472.View
{
    public partial class AdminStartupOptionWindow : Window
    {
        public bool ShouldShutdownApplication { get; private set; }

        public AdminStartupOptionWindow(MainWindowViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }

        private void BackToLogin_Click(object sender, RoutedEventArgs e)
        {
            ShouldShutdownApplication = false;
            DialogResult = false;
        }

        private void DefaultStart_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm)
            {
                if (vm.IsStartupSelectionFileRequired && !vm.HasStartupFeatureSelectionFile())
                {
                    MessageBox.Show(
                        "找不到 StartupFeatureSelection.ini，請先以 Admin 登入並設定預設啟動項目。",
                        "啟動設定不存在",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    ShouldShutdownApplication = false;
                    DialogResult = false;
                    return;
                }

                if (vm.IsStartupOptionSaveEnabled)
                {
                    vm.SaveStartupFeatureOptions();
                }

                ShouldShutdownApplication = false;
                DialogResult = true;
            }

            return;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            ShouldShutdownApplication = true;
            Close();
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm && vm.IsStartupOptionEditable)
            {
                foreach (var option in vm.StartupFeatureOptions)
                    option.IsEnabled = option.IsAvailable;
            }
        }

        private void SelectNone_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm && vm.IsStartupOptionEditable)
            {
                foreach (var option in vm.StartupFeatureOptions)
                    option.IsEnabled = false;
            }
        }
    }
}