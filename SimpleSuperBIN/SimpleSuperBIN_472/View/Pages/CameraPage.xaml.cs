using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Win_VisionControl_DLL.ViewModel;

namespace SimpleSuperbIN_472.View.Pages
{
    /// <summary>
    /// CameraPage.xaml 的互動邏輯
    /// </summary>
    public partial class CameraPage : UserControl
    {
        public CameraPage()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            var vm = this.DataContext as VisionUserControlModel;
            if (vm != null)
            {
                vm.ContainerWidth = visionViewer.ActualWidth;
                vm.ContainerHeight = visionViewer.ActualHeight;
            }
        }
    }
}
