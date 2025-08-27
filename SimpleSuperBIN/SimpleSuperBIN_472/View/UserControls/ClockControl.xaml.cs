using System.Windows.Controls;
using SimpleSuperBIN_472.ViewModel.ControlModel;

namespace SimpleSuperBIN_472.View.UserControls
{
    /// <summary>
    /// ClockControlPanel.xaml 的互動邏輯
    /// </summary>
    public partial class ClockControl : UserControl
    {
        public ClockControl()
        {
            InitializeComponent();
            this.DataContext = new ClockControlModel();
        }
    }
}
