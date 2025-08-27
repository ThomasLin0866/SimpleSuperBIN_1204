using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperBIN.Framework;
using SimpleSuperBIN.ViewModel;
using Win_DXFConverter_DLL.ViewModel;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperBIN.View.Pages
{
    /// <summary>
    /// CanvasPage.xaml 的互動邏輯
    /// </summary>
    public partial class CanvasPage : UserControl
    {
        public CanvasPage()
        {
            InitializeComponent();
            _DXForgVM = (this.DataContext as CanvasPageModel).DXForgVM;
            _DXFVM = (this.DataContext as CanvasPageModel).DXFVM;
        }

        private DxfCanvasUserControlModel _DXForgVM = null;
        private DxfCanvasUserControlModel _DXFVM = null;
        public double _Property_ModelTranslateScale { get => _DXForgVM.TranslateScale; }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is DxfCanvasUserControlModel vm)
            {
                vm.PropertyChanged -= Vm_PropertyChanged;
                vm.PropertyChanged += Vm_PropertyChanged;
            }
        }

        private void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DxfCanvasUserControlModel.DrawThick))
            {

            }
        }

        public double _Fun_FitDrawThick(double basicDrawThick = 1.0)
        {
            double rtn = basicDrawThick;
            return rtn;
        }
    }
}
