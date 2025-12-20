using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_472.ViewModel;
using System.Windows;

namespace SimpleSuperbIN_472.View
{
    /// <summary>
    /// ErrorCodeAlertWindow.xaml 的互動邏輯
    /// </summary>
    public partial class ErrorCodeAlertWindow : Window
    {
        public ErrorCodeAlertWindow(IMessenger messenger, ErrorCodeAlertWindowViewModel errorCodeAlertWindowViewModel)
        {
            InitializeComponent();
            _Messenger = messenger;
            _ViewModel = errorCodeAlertWindowViewModel;
            _ViewModel.CloseWindow += _ViewModel_CloseWindow;
            this.DataContext = _ViewModel;
            _ViewModel.RequestClose += _ViewModel_RequestClose;
        }

        private void _ViewModel_RequestClose(bool? requestClose)
        {
            _ViewModel.IsOKPressed = (bool)requestClose ? true : false;
            Close();
        }

        private void _ViewModel_CloseWindow()
        {
            Close();
        }

        #region Fields

        private readonly IMessenger _Messenger;
        private ErrorCodeAlertWindowViewModel _ViewModel;

        #endregion
    }
}
