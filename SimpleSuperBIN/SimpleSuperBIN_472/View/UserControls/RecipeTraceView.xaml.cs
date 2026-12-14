using System.Windows.Controls;
using System.Windows.Input;
using SimpleSuperbIN_472.Model;
using SimpleSuperbIN_472.ViewModel.ControlModel;

namespace SimpleSuperbIN_472.View.UserControls
{
    public partial class RecipeTraceView : UserControl
    {
        public RecipeTraceView()
        {
            InitializeComponent();
        }

        private void TraceList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is RecipeTraceListModel vm && TraceList.SelectedItem is RecipeTraceEntry entry)
                vm.ReloadRecipe(entry);
        }
    }
}
