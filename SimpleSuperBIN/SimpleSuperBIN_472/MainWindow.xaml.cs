using System.Windows;
using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperBIN_472.ViewModel;
using Win_SuperBBase_472.ViewModel;

namespace SimpleSuperBIN_472
{
    /// <summary>
    /// MainWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var message = WeakReferenceMessenger.Default;
            var LogListDataContext = new LogMessageControlModel(message);
            LogList = new Win_SuperBBase_472.View.LogMessageControl(LogListDataContext);
            this.DataContext = new ViewModel.MainWindowViewModel(message, LogListDataContext);
            //var t = typeof(SimpleSuperBIN_DLL.Enum.PageEnum);
        }

        private void Window_Closed(object sender, System.EventArgs e)
        {
            (this.DataContext as ViewModel.MainWindowViewModel)?.Dispose();
        }
    }
}
