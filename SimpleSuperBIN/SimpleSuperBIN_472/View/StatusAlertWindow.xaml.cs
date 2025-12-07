using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_472.ViewModel;
using System;
using System.Windows;

namespace SimpleSuperbIN_472.View
{
    /// <summary>
    /// StatusAlertWindow.xaml 的互動邏輯
    /// </summary>
    public partial class StatusAlertWindow : Window
    {
        public StatusAlertWindow(IMessenger messenger, StatusAlertWindowViewModel statusAlertWindowViewModel)
        {
            InitializeComponent();
            _Messenger = messenger;
            _ViewModel = statusAlertWindowViewModel;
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
        private StatusAlertWindowViewModel _ViewModel;

        #endregion
    }
}
