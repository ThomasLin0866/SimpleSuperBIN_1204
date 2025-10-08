using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperBIN_472.ViewModel;
using Win_DXFConverter_DLL.ViewModel;
using Win_SuperBBase_472.ViewModel;

namespace SimpleSuperBIN_472
{
    /// <summary>
    /// MainWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var message = WeakReferenceMessenger.Default;
            var LogListDataContext = new LogMessageControlModel(message);
            LogList = new Win_SuperBBase_472.View.LogMessageControl(LogListDataContext);
            this.DataContext = new ViewModel.MainWindowViewModel(message, LogListDataContext);
            if (this.DataContext is ViewModel.MainWindowViewModel vm)
            {
                vm.OnDxfCanvasesUpdated -= DxfCanvasesUpdated;
                vm.OnDxfCanvasesUpdated += DxfCanvasesUpdated;
            }
            //var t = typeof(SimpleSuperBIN_DLL.Enum.PageEnum);
        }

        private void DxfCanvasesUpdated()
        {
            if (this.DataContext is ViewModel.MainWindowViewModel vm)
            {
                if (vm.DxfCanvases != null && vm.DxfCanvases.Count > 0)
                {
                    canvasBigDXF.Children.Clear();
                    double scale = 2;// vm.DXFVM.DxfBounds.Width / 300;
                    for (int i = 0; i < vm.DxfCanvases.Count; i++)
                    {
                        var bmp = vm.DxfCanvases[i]; // RenderTargetBitmap
                        var img = new Image { Source = bmp, Width = bmp.PixelWidth, Height = bmp.PixelHeight };
                        Canvas.SetLeft(img, vm.AddtoChuckOffsets[i].X * scale); // 可依需求調整位置
                        Canvas.SetTop(img, vm.AddtoChuckOffsets[i].Y * scale);
                        canvasBigDXF.Children.Add(img);
                    }
                }
                else
                {
                    canvasBigDXF.Children.Clear();
                }
            }
        }

        private void Window_Closed(object sender, System.EventArgs e)
        {
            (this.DataContext as ViewModel.MainWindowViewModel)?.Dispose();
        }
    }
}
