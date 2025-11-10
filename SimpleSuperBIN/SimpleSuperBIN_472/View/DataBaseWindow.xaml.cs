using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperBIN_472.ViewModel;
using System.Windows;

namespace SimpleSuperBIN_472.View
{
    /// <summary>
    /// DataBaseWindow.xaml 的互動邏輯
    /// </summary>
    public partial class DataBaseWindow : Window
    {
        public DataBaseWindow(IMessenger messenger)
        {
            InitializeComponent();
            _Messenger = messenger;
            _ViewModel = new DataBaseWindowViewModel(messenger);
            _ViewModel.CloseWindow += _ViewModel_CloseWindow;
            this.DataContext = _ViewModel;
        }

        public DataBaseWindow(IMessenger messenger, DataBaseWindowViewModel dataBaseWindowViewModel)
        {
            InitializeComponent();
            _Messenger = messenger;
            _ViewModel = dataBaseWindowViewModel;
            _ViewModel.CloseWindow += _ViewModel_CloseWindow;
            this.DataContext = _ViewModel;
        }

        private void _ViewModel_CloseWindow()
        {
            Close();
        }

        #region Fields

        private readonly IMessenger _Messenger;
        private DataBaseWindowViewModel _ViewModel;

        #endregion

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {

        }
    }
}
