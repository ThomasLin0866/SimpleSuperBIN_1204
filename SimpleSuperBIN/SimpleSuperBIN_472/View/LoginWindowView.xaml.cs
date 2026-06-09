using System.Windows;
using SimpleSuperbIN_472.ViewModel;

namespace SimpleSuperbIN_472.View
{
    /// <summary>
    /// LoginWindow.xaml 的互動邏輯
    /// </summary>
    public partial class LoginWindowView : Window
    {
        private LoginWindowViewModel _ViewModel;

        public LoginWindowView(LoginWindowViewModel loginWindowViewModel)
        {
            InitializeComponent();
            _ViewModel = loginWindowViewModel;
            _ViewModel.CloseWindow += _ViewModel_CloseWindow;
            _ViewModel.ClearPassword += ViewModel_ClearPassword;
            this.DataContext = _ViewModel;
        }

        private void ViewModel_ClearPassword()
        {
            PasswordBox.Clear();
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is LoginWindowViewModel vm)
                vm.PasswordInput = PasswordBox.Password;
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.Property == DataContextProperty)
            {
                if (PasswordBox != null)
                    PasswordBox.Clear();
            }
        }

        private void _ViewModel_CloseWindow(bool? dialogResult)
        {
            DialogResult = dialogResult;
            Close();
        }

        protected override void OnClosed(System.EventArgs e)
        {
            if (_ViewModel != null)
            {
                _ViewModel.CloseWindow -= _ViewModel_CloseWindow;
                _ViewModel.ClearPassword -= ViewModel_ClearPassword;
            }

            base.OnClosed(e);
        }
    }
}
