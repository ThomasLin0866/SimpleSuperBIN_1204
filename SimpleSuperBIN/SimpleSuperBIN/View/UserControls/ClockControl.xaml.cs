using System.Windows.Controls;
using SimpleSuperBIN.ViewModel.ControlModel;

namespace SimpleSuperBIN.View.UserControls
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
