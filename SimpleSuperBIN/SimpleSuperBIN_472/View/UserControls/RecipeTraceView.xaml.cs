using System.Windows.Controls;
using SimpleSuperbIN_472.ViewModel.ControlModel;

namespace SimpleSuperbIN_472.View.UserControls
{
    public partial class RecipeTraceView : UserControl
    {
        public RecipeTraceView()
        {
            InitializeComponent();
            this.DataContext = new RecipeTraceListModel();
        }
    }
}
