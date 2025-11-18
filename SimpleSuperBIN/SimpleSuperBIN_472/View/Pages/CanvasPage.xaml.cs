using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using SimpleSuperbIN_472.ViewModel;
using Win_DXFConverter_DLL.ViewModel;

namespace SimpleSuperbIN_472.View.Pages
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

        private void Vm_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DxfCanvasUserControlModel.DrawThick))
            {

            }
        }

        public double _Fun_FitDrawThick(double basicDrawThick = 1.0)
        {
            double rtn = basicDrawThick;
            if (null == dxfControlorg) return rtn;
            if (dxfControlorg.ActualWidth == 0 || dxfControlorg.ActualHeight == 0) return rtn;
            double width = (double)System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width;
            double height = (double)System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height;
            using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero))
            {
                float dpiX = g.DpiX; // 通常為 96、120、144 等等
                float dpiY = g.DpiY;

                width /= dxfControlorg.ActualWidth;
                height /= dxfControlorg.ActualHeight;

                rtn = basicDrawThick / Math.Max(width, height);
                rtn /= _Property_ModelTranslateScale;
            }
            return rtn;
        }
    }
}
