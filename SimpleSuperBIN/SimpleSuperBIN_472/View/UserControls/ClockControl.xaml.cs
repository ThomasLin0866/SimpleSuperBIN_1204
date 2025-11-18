using System.Windows.Controls;
using SimpleSuperbIN_472.ViewModel.ControlModel;

namespace SimpleSuperbIN_472.View.UserControls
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
