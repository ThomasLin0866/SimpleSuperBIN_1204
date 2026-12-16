using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Win_DXFConverter_DLL.ViewModel;
using Win_SuperBBase_472.ViewModel;

namespace SimpleSuperbIN_472
{
    /// <summary>
    /// MainWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MainWindow : Window
    {
        private ViewModel.MainWindowViewModel _ViewModel;
        private int _PointValidationErrorCount = 0;

        public MainWindow()
        {
            InitializeComponent();
            // 取得目前組件的版本
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            // 設定視窗標題
            this.Title = $"SuperbCON ver{version}";

            //var message = WeakReferenceMessenger.Default;
            //var LogListDataContext = new LogMessageControlModel(message);
            //LogList = new Win_SuperBBase_472.View.LogMessageControl(LogListDataContext);
            //_ViewModel = new ViewModel.MainWindowViewModel(message, LogListDataContext);
            //_ViewModel.OnDxfCanvasesUpdated -= DxfCanvasesUpdated;
            //_ViewModel.OnDxfCanvasesUpdated += DxfCanvasesUpdated;
            //_ViewModel.PropertyChanged += ViewModelPropertyChanged;
            //this.DataContext = _ViewModel;
            this.DataContextChanged += MainWindow_DataContextChanged;
            Validation.AddErrorHandler(PointListBox, PointListBox_ValidationError);
        }

        private void MainWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is ViewModel.MainWindowViewModel oldVm)
            {
                oldVm.OnDxfCanvasesUpdated -= DxfCanvasesUpdated;
                oldVm.PropertyChanged -= ViewModelPropertyChanged;
            }

            if (e.NewValue is ViewModel.MainWindowViewModel newVm)
            {
                _ViewModel = newVm;
                _ViewModel.OnDxfCanvasesUpdated -= DxfCanvasesUpdated; // 防呆：避免重複訂閱
                _ViewModel.OnDxfCanvasesUpdated += DxfCanvasesUpdated;
                _ViewModel.PropertyChanged -= ViewModelPropertyChanged;
                _ViewModel.PropertyChanged += ViewModelPropertyChanged;
            }
        }

        private void PointListBox_ValidationError(object sender, ValidationErrorEventArgs e)
        {
            if (e.Action == ValidationErrorEventAction.Added)
                _PointValidationErrorCount++;
            else if (e.Action == ValidationErrorEventAction.Removed)
                _PointValidationErrorCount--;

            if (_PointValidationErrorCount < 0)
                _PointValidationErrorCount = 0;

            if (DataContext is ViewModel.MainWindowViewModel vm)
                vm.HasPointValidationError = _PointValidationErrorCount > 0;
        }

        private void ViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "VisionZoom")
            {
                _scrollCentered = false;
            }
        }

        private void Window_Closed(object sender, System.EventArgs e)
        {
            _ViewModel?.Dispose();
        }

        public ObservableCollection<DxfCanvasUserControlModel> DXFControlModelsList { get; set; } = new ObservableCollection<DxfCanvasUserControlModel>();

        private void DxfCanvasesUpdated(string action)
        {
            switch (action)
            {
                case "Add":
                    {
                        var currentModel = _ViewModel.DXFVM;
                        var clonedModel = currentModel.Clone();
                        clonedModel.ControlBackground = Brushes.Transparent;
                        clonedModel.CurrentMouseMode = MouseModeEnum.Disabled;
                        clonedModel.AllowSelectedListSize = 0;
                        clonedModel.UpdateDisplay();

                        clonedModel.PositionX = _ViewModel.RecipeManagerList[DXFControlModelsList.Count].ChuckOffsetX - (clonedModel.DxfCanvasCenterX - clonedModel.DxfBoundsLeft);
                        clonedModel.PositionY = _ViewModel.RecipeManagerList[DXFControlModelsList.Count].ChuckOffsetY - (clonedModel.DxfCanvasCenterY - clonedModel.DxfBoundsTop);

                        clonedModel.Index = DXFControlModelsList.Count;

                        DXFControlModelsList.Add(clonedModel);
                        break;
                    }
                case "Clear":
                    {
                        DXFControlModelsList.Clear();
                        break;
                    }
            }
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
                        if (!isDragging)
                        {
                            clickOffset = new Point(mousePos.X, mousePos.Y);
                            userControl.CaptureMouse();
                        }
                        isDragging = true;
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
                double deltaX = mousePos.X - clickOffset.X;
                double deltaY = mousePos.Y - clickOffset.Y;
                Console.WriteLine($"Mouse Move ({clickOffset.X}, {clickOffset.Y}) to ({mousePos.X}, {mousePos.Y}), Delta ({deltaX}, {deltaY})");
                model.PositionX = deltaX + _ViewModel.RecipeManagerList[_ViewModel.SelectedDXFControl.Index].ChuckOffsetX - (model.DxfCanvasCenterX - model.DxfBoundsLeft);
                model.PositionY = deltaY + _ViewModel.RecipeManagerList[_ViewModel.SelectedDXFControl.Index].ChuckOffsetY - (model.DxfCanvasCenterY - model.DxfBoundsTop);

                _ViewModel.AddtoChuckOffsetX = deltaX;
                _ViewModel.AddtoChuckOffsetY = deltaY;
            }
        }

        private void UserControl_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (isDragging && e.LeftButton == MouseButtonState.Released)
            {
                var userControl = sender as UserControl;
                var canvas = FindParentCanvas(userControl);
                if (canvas != null && userControl.DataContext is DxfCanvasUserControlModel model)
                {
                    // Update AddtoChuckOffsetX and AddtoChuckOffsetY in ViewModel
                }
            }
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

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            scroll2DMappingViewer.LayoutUpdated += Scroll2DMappingViewer_LayoutUpdated;

            _ViewModel?.SyncAlertWindowPositions(this.Left, this.Top, this.Width, this.Height);
        }

        private const double MainContentMinWidth = 1580;
        private const double MainContentMinHeight = 850;

        // 內容尺寸 = max(可視範圍, 最小尺寸)：視窗夠大時填滿，不足時由外層捲軸接手；
        // 維持有限尺寸，內層 ScrollViewer 才不會因無限大量測而失去局部捲動。
        private void MainContentScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.ViewportWidthChange == 0 && e.ViewportHeightChange == 0)
                return;

            double width = Math.Max(MainContentScrollViewer.ViewportWidth, MainContentMinWidth);
            double height = Math.Max(MainContentScrollViewer.ViewportHeight, MainContentMinHeight);

            if (Math.Abs(MainContentHost.Width - width) > 0.5)
                MainContentHost.Width = width;
            if (Math.Abs(MainContentHost.Height - height) > 0.5)
                MainContentHost.Height = height;
        }

        private bool _scrollCentered = false;
        private void Scroll2DMappingViewer_LayoutUpdated(object sender, EventArgs e)
        {
            if (_scrollCentered)
                return;

            if (scroll2DMappingViewer.ExtentWidth > scroll2DMappingViewer.ViewportWidth &&
                scroll2DMappingViewer.ExtentHeight > scroll2DMappingViewer.ViewportHeight)
            {
                scroll2DMappingViewer.ScrollToHorizontalOffset((scroll2DMappingViewer.ExtentWidth - scroll2DMappingViewer.ViewportWidth) / 2);
                scroll2DMappingViewer.ScrollToVerticalOffset((scroll2DMappingViewer.ExtentHeight - scroll2DMappingViewer.ViewportHeight) / 2);
                _scrollCentered = true; // 只置中一次
            }
        }
    }
}
