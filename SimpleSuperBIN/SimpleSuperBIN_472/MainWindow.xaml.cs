using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Messaging;
using Win_DXFConverter_DLL.View.UserControls;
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

        public ObservableCollection<DxfCanvasUserControl> DXFControlsList { get; set; } = new ObservableCollection<DxfCanvasUserControl>();
        public ObservableCollection<DxfCanvasUserControlModel> DXFControlModelsList { get; set; } = new ObservableCollection<DxfCanvasUserControlModel>();

        private void DxfCanvasesUpdated()
        {
            if (this.DataContext is ViewModel.MainWindowViewModel vm)
            {
                if (DXFControlsList.Count >= 9)
                {
                    MessageBox.Show($"最多只允許9個DXF");
                    return;
                }
                var currentModel = vm.DXFVM;
                var clonedModel = currentModel.Clone();
                clonedModel.CurrentMouseMode = MouseModeEnum.Disabled;
                clonedModel.AllowSelectedListSize = 0;
                clonedModel.UpdateDisplay();

                var newDxfControl = new DxfCanvasUserControl();
                double scale = 2;
                Canvas.SetLeft(newDxfControl, vm.AddtoChuckOffsets[vm.AddtoChuckOffsets.Count - 1].X * scale);
                Canvas.SetTop(newDxfControl, vm.AddtoChuckOffsets[vm.AddtoChuckOffsets.Count - 1].Y * scale);
                newDxfControl.DataContext = clonedModel;

                DXFControlsList.Add(newDxfControl);
                DXFControlModelsList.Add(clonedModel);
                vm.DXFControlList = DXFControlModelsList;
            }
        }

        private void DxfCanvasesUpdated_Back()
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

        private bool isDragging = false;
        private Point clickPosition;
        private void Window_Closed(object sender, System.EventArgs e)
        {
            (this.DataContext as ViewModel.MainWindowViewModel)?.Dispose();
        }

        private void UserControl_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            isDragging = false;
            return;
            isDragging = true;
            clickPosition = e.GetPosition(this);
            this.CaptureMouse();
        }

        private void UserControl_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (isDragging)
            {
                var parent = this.Parent as Canvas;
                var mousePos = e.GetPosition(parent);
                Canvas.SetLeft(this, mousePos.X - clickPosition.X);
                Canvas.SetTop(this, mousePos.Y - clickPosition.Y);
            }
        }

        private void UserControl_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            isDragging = false;
            this.ReleaseMouseCapture();
        }
    }
}
