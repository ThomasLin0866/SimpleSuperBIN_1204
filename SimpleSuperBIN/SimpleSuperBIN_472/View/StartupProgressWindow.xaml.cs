using SimpleSuperbIN_472.ViewModel;
using System.Windows;

namespace SimpleSuperbIN_472.View
{
    public partial class StartupProgressWindow : Window
    {
        public StartupProgressWindow(MainWindowViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }
    }
}
