using System.Windows;
using SimpleSuperBIN_472.ViewModel;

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
            this.DataContext = new MainWindowViewModel();
            //var t = typeof(SimpleSuperBIN_DLL.Enum.PageEnum);
        }
    }
}
