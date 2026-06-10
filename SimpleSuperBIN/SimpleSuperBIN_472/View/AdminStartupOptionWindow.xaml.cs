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

        private void BackToLogin_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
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

                    DialogResult = false;
                    Close();
                    return;
                }

                if (vm.IsStartupOptionSaveEnabled)
                {
                    vm.SaveStartupFeatureOptions();
                }

                DialogResult = true;
                Close();
            }

            return;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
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

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!DialogResult.HasValue)
            {
                DialogResult = null;
            }
            base.OnClosing(e);
        }

    }
}