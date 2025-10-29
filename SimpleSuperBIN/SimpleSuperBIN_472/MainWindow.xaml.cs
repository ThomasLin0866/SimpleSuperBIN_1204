using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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
            _ViewModel = new ViewModel.MainWindowViewModel(message, LogListDataContext);
            _ViewModel.OnDxfCanvasesUpdated -= DxfCanvasesUpdated;
            _ViewModel.OnDxfCanvasesUpdated += DxfCanvasesUpdated;
            this.DataContext = _ViewModel;
        }

        private ViewModel.MainWindowViewModel _ViewModel;

        private void Window_Closed(object sender, System.EventArgs e)
        {
            _ViewModel?.Dispose();
        }

        public ObservableCollection<DxfCanvasUserControlModel> DXFControlModelsList { get; set; } = new ObservableCollection<DxfCanvasUserControlModel>();

        private void DxfCanvasesUpdated()
        {
            if (DXFControlModelsList.Count >= 9)
            {
                MessageBox.Show($"最多只允許9個DXF");
                return;
            }
            var currentModel = _ViewModel.DXFVM;
            var clonedModel = currentModel.Clone();
            clonedModel.ControlBackground = Brushes.Transparent;
            clonedModel.CurrentMouseMode = MouseModeEnum.Disabled;
            clonedModel.AllowSelectedListSize = 0;
            clonedModel.UpdateDisplay();

            double scale = 2.0;
            clonedModel.PositionX = (clonedModel.DxfBounds.Left + _ViewModel.AddtoChuckOffsets.Last().X) * scale;
            clonedModel.PositionY = (clonedModel.DxfBounds.Top + _ViewModel.AddtoChuckOffsets.Last().Y) * scale;

            clonedModel.Index = DXFControlModelsList.Count;

            DXFControlModelsList.Add(clonedModel);
            _ViewModel.DXFControlList = DXFControlModelsList;
        }

        private bool dragEnabled = false;
        private bool isDragging = false;
        private Point clickOffset;

        private void UserControl_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var userControl = sender as UserControl;
            var canvas = FindParentCanvas(userControl);
            if (canvas != null && userControl.DataContext is DxfCanvasUserControlModel model)
            {
                _ViewModel.SelectedDXFControl = model;
                var mousePos = e.GetPosition(canvas);

                if (e.RightButton == MouseButtonState.Pressed)
                {
                    dragEnabled = false;
                    isDragging = false;
                    userControl.ReleaseMouseCapture();
                }
                else if(e.LeftButton == MouseButtonState.Pressed)
                {
                    if (!dragEnabled)
                    {
                        dragEnabled = true;
                        // 可加提示：已啟用拖曳，請再點一次左鍵開始拖曳
                    }
                    else
                    {
                        clickOffset = new Point(mousePos.X - model.PositionX, mousePos.Y - model.PositionY);
                        isDragging = true;
                        userControl.CaptureMouse();
                    }
                }
            }
        }

        private void UserControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging || !dragEnabled || e.LeftButton != MouseButtonState.Pressed)
                return;

            var userControl = sender as UserControl;
            var canvas = FindParentCanvas(userControl);
            if (canvas != null && userControl.DataContext is DxfCanvasUserControlModel model)
            {
                var mousePos = e.GetPosition(canvas);
                double scale = 2.0;

                model.PositionX = mousePos.X - clickOffset.X;
                model.PositionY = mousePos.Y - clickOffset.Y;


                _ViewModel.AddtoChuckOffsetX = model.PositionX / scale - model.DxfBounds.Left;
                _ViewModel.AddtoChuckOffsetY = model.PositionY / scale - model.DxfBounds.Top;
            }
        }

        private void UserControl_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            isDragging = false;
            (sender as UserControl)?.ReleaseMouseCapture();
        }

        private Canvas FindParentCanvas(DependencyObject child)
        {
            while (child != null && !(child is Canvas))
            {
                child = VisualTreeHelper.GetParent(child);
            }
            return child as Canvas;
        }
    }
}
