using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Messaging;
using Win_SuperBBase_DLL.Model.Config;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperBIN_472.View.Pages
{
    /// <summary>
    /// LaserPage.xaml 的互動邏輯
    /// </summary>
    public partial class LaserPage : UserControl
    {
        public LaserPage()
        {
            InitializeComponent();
        }

        private IMessenger _messenger;
        public void SetMessenger(IMessenger messenger)
        {
            _messenger = messenger;
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is TreeItemViewModel treeItemViewModel)
            {
                _messenger?.Send(new LASType() { HarmonicsModulePosition = treeItemViewModel.ModelName });
            }
        }
    }
}
