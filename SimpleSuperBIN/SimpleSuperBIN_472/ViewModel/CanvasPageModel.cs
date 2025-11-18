using IxMilia.Dxf;
using IxMilia.Dxf.Entities;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Win_DXFConverter_DLL.Model;
using Win_DXFConverter_DLL.Model.Service;
using Win_DXFConverter_DLL.ViewModel;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    public class CanvasPageModel: NotifyObjectBase
    {
        public override string ModelName { get; set; } = "CanvasPageModel";

        public CanvasPageModel()
        {
        }

        public CanvasPageModel(string defaultDxfFile)
        {
            _dxfParser = new DxfParserService();
            ZoomInCommand = new RelayCommand(_ => ZoomAtCenter(1.1), _ => Scale > 0);
            ZoomOutCommand = new RelayCommand(_ => ZoomAtCenter(1 / 1.1), _ => Scale > 0);
            ResetViewCommand = new RelayCommand(_ => ResetView());

            PathDXFFile = defaultDxfFile;

            DXForgVM = new DxfCanvasUserControlModel();
            DXFVM = new DxfCanvasUserControlModel();
            LoadDXForgCommand = new RelayCommand(param => LoadDxfFile(param));
            LoadDXFCommand = new RelayCommand(_ => DXFVM.LoadDxfFile());
        }

        #region Fields

        private DxfCanvasUserControlModel _DXForgVM;
        private DxfCanvasUserControlModel _DXFVM;
        private List<DxfPathInfo> _SelectedPaths = new List<DxfPathInfo>();
        private List<DxfRangeSize> _SelectedSizes = new List<DxfRangeSize>();

        private readonly DxfParserService _dxfParser;
        public ObservableCollection<DxfDrawable> DxfDrawables { get; } = new ObservableCollection<DxfDrawable>();
        public Rect DxfBounds { get; private set; }

        private double[] _Bound = new double[4];

        private double _scale = 1.0;
        private Point _translatePos = new Point(0, 0);
        private double _DrawThick = 0.01;
        private Rect _DXF_Split_Rect = new Rect(0, 0, 0, 0);
        private string _PathDXFFile = "";

        private bool IsUpdateBound = false;

        private List<DxfModel> _allParsedModels = new List<DxfModel>();
        private DxfAcadVersion _DxfVersion = DxfAcadVersion.Min;

        private int _ListDisplayLayersSelectedIndex = -1;
        public List<string> ListDisplayLayers { get; set; } = new List<string>();

        #endregion

        #region Properties

        public DxfCanvasUserControlModel DXForgVM
        {
            get { return _DXForgVM == null ? _DXForgVM : null; }
            set { _DXForgVM = value; OnPropertyChanged(nameof(DXForgVM)); } }
        public DxfCanvasUserControlModel DXFVM 
        { 
            get { return _DXFVM == null ? _DXFVM : null; }
            set { _DXFVM = value; OnPropertyChanged(nameof(DXFVM)); }
        }

        public int ListDisplayLayersSelectedIndex { get => _ListDisplayLayersSelectedIndex; set { _ListDisplayLayersSelectedIndex = value; OnPropertyChanged(nameof(ListDisplayLayersSelectedIndex)); } }

        public string PathDXFFile { get => _PathDXFFile; set { _PathDXFFile = value; OnPropertyChanged(nameof(PathDXFFile)); } }

        public double BoundL
        {
            get => _Bound[0];
            set { _Bound[0] = value; OnPropertyChanged(nameof(BoundL)); }
        }
        public double BoundT
        {
            get => _Bound[1];
            set { _Bound[1] = value; OnPropertyChanged(nameof(BoundT)); }
        }
        public double BoundR
        {
            get => _Bound[2];
            set { _Bound[2] = value; OnPropertyChanged(nameof(BoundR)); }
        }
        public double BoundB
        {
            get => _Bound[3];
            set { _Bound[3] = value; OnPropertyChanged(nameof(BoundB)); }
        }

        public double Scale
        {
            get => _scale;
            set
            {
                _scale = value;
                OnPropertyChanged(nameof(Scale));
            }
        }

        public Rect DXF_Split_Rect
        {
            get => _DXF_Split_Rect;
            set
            {
                _DXF_Split_Rect = value;
                OnPropertyChanged(nameof(DXF_Split_Rect));
            }
        }

        public Point TranslatePos
        {
            get => _translatePos;
            set { _translatePos = value; OnPropertyChanged(nameof(TranslatePos)); }
        }

        public double ViewportWidth { get; set; }
        public double ViewportHeight { get; set; }

        public double DrawThick
        {
            get => _DrawThick;
            set { _DrawThick = value; OnPropertyChanged(nameof(DrawThick)); }
        }

        public List<DxfPathInfo> SelectedPaths
        {
            get => _SelectedPaths;
            set
            {
                _SelectedPaths = value;
                OnPropertyChanged(nameof(SelectedPaths));
            }
        }

        public string ErrorMessage { get; set; } = "";

        #endregion

        #region SubFuntions

        private void UpdateSelectedPaths(string param)
        {
            LayerDisplayMode curDisplayMode = LayerDisplayMode.AllLayers;
            object selectedGroupItem = null;
            switch (param)
            {
                case "DXForg":
                    {
                        _SelectedPaths = DXForgVM.AllParsedModels.SelectMany(m => m.Paths).ToList();
                        curDisplayMode = DXForgVM.CurrentDisplayMode;
                        selectedGroupItem = DXForgVM.SelectedGroupItem;
                        ListDisplayLayers = DXForgVM.LayerGroups.Select(group => group.ModelName).ToList();
                        break;
                    }
                case "DXF":
                    {
                        _SelectedPaths = DXFVM.AllParsedModels.SelectMany(m => m.Paths).ToList();
                        curDisplayMode = DXFVM.CurrentDisplayMode;
                        selectedGroupItem = DXFVM.SelectedGroupItem;
                        ListDisplayLayers = DXForgVM.LayerGroups.Select(group => group.ModelName).ToList();
                        break;
                    }
                default:return;
            }
            ListDisplayLayersSelectedIndex = 0;
            switch (curDisplayMode)
            {
                case LayerDisplayMode.AllLayers:
                default:
                    {
                        if (selectedGroupItem is LayerGroupViewModel sl)
                        {
                            _SelectedPaths = _SelectedPaths.Where(p => p.LayerName == sl.ModelName).ToList();
                        }
                        break;
                    }
                case LayerDisplayMode.ByEntity:
                    {
                        if (selectedGroupItem is EntityGroupViewModel sl)
                        {
                            _SelectedPaths = _SelectedPaths.Where(p => p.EntityType == sl.EntityType).ToList();
                        }
                        break;
                    }
                case LayerDisplayMode.ByColor:
                    {
                        if (selectedGroupItem is ColorGroupViewModel sl)
                        {
                            _SelectedPaths = _SelectedPaths.Where(p => p.ResolvedColor == sl.Color).ToList();
                        }
                        break;
                    }
            }
        }

        private void UpdateSelectedSizes()
        {
            _SelectedSizes.Clear();
            int idx = -1;
            foreach (var cell in _SelectedPaths)
            {
                var tmp = new DxfRangeSize();
                switch (cell.EntityType)
                {
                    case DxfEntityType.Line:
                    case DxfEntityType.LwPolyline:
                    case DxfEntityType.Point:
                        {
                            if (cell.Vertices != null && cell.Vertices.Any())
                            {
                                tmp = new DxfRangeSize()
                                {
                                    Index = ++idx,
                                    Left = cell.Vertices.Select(p => p.X).Min(),
                                    Top = cell.Vertices.Select(p => p.Y).Min(),
                                    Right = cell.Vertices.Select(p => p.X).Max(),
                                    Bottom = cell.Vertices.Select(p => p.Y).Max(),
                                    Handle = cell.Handle
                                };
                            }
                            break;
                        }
                    case DxfEntityType.Circle:
                        {
                            tmp = new DxfRangeSize()
                            {
                                Index = ++idx,
                                Left = cell.Center.X - cell.Radius,
                                Top = cell.Center.Y - cell.Radius,
                                Right = cell.Center.X + cell.Radius,
                                Bottom = cell.Center.Y + cell.Radius,
                                Handle = cell.Handle
                            };
                            break;
                        }
                    case DxfEntityType.Arc:
                        {
                            double startAngleRad = cell.StartAngle * Math.PI / 180.0;
                            double endAngleRad = cell.EndAngle * Math.PI / 180.0;

                            // 調整 endAngleRad，確保它大於 startAngleRad，以便正確處理跨越 360/0 度的情況
                            // 例如，從 300度 到 30度 (應該是 300度到 390度)
                            if (endAngleRad < startAngleRad)
                            {
                                endAngleRad += 2 * Math.PI;
                            }

                            // 1. 考慮起始點和結束點
                            double startX = cell.Center.X + cell.Radius * Math.Cos(startAngleRad);
                            double startY = cell.Center.Y + cell.Radius * Math.Sin(startAngleRad);
                            double endX = cell.Center.X + cell.Radius * Math.Cos(endAngleRad);
                            double endY = cell.Center.Y + cell.Radius * Math.Sin(endAngleRad);

                            tmp = new DxfRangeSize()
                            {
                                Index = ++idx,
                                Left = Math.Min(startX, endX),
                                Top = Math.Min(startY, endY),
                                Right = Math.Max(startX, endX),
                                Bottom = Math.Max(startY, endY),
                                Handle = cell.Handle
                            };

                            // 2. 考慮通過四個軸點 (0°, 90°, 180°, 270°) 的極值點
                            // 檢查弧線是否「掃過」了這些角度
                            double[] quadrantAngles = { 0, Math.PI / 2, Math.PI, 3 * Math.PI / 2 }; // 0, 90, 180, 270 度 (弧度)

                            foreach (double angleRad in quadrantAngles)
                            {
                                // 檢查這個象限角度是否在弧線的掃描範圍內
                                // 注意浮點數比較可能需要容忍度
                                if (angleRad >= startAngleRad && angleRad <= endAngleRad ||
                                    (angleRad + 2 * Math.PI >= startAngleRad && angleRad + 2 * Math.PI <= endAngleRad)) // 處理跨越 360/0 的情況
                                {
                                    double currentX = cell.Center.X + cell.Radius * Math.Cos(angleRad);
                                    double currentY = cell.Center.Y + cell.Radius * Math.Sin(angleRad);
                                    tmp.UpdateBounds(currentX, currentY);
                                }
                            }
                            break;
                        }
                }
                _SelectedSizes.Add(tmp);
            }
        }

        #endregion

        private void LoadDxfFile(object param)
        {
            if (param is string sFlag)
            {
                string[] layerNames;
                switch (sFlag)
                {
                    case "DXForg":
                        {
                            DXForgVM.LoadDxfFile();
                            //DXForgVM.ResetViewCommand.Execute(null);
                            break;
                        }
                    case "DXF":
                        {
                            DXFVM.LoadDxfFile();
                            //DXFVM.ResetViewCommand.Execute(null);
                            break;
                        }
                }
                UpdateSelectedPaths(sFlag);
                UpdateSelectedSizes();

            }
            else if (param is Button btn)
            {
                Debug.WriteLine($"接收到按鈕: {btn.Name}");
            }
        }

        /// <summary>
        /// 將與 UI 無關的 DxfModel，轉換為 WPF 可以渲染的 DxfDrawable 物件。
        /// </summary>
        private void ConvertModelToDrawables(List<DxfPathInfo> model, double _drawThick, Brush _polylineStrokeBrush, List<DxfPathInfo> highlightPaths = null)
        {
            Point originPos = new Point(0, 0);
            var polylineCompositeGeometry = new PathGeometry { FillRule = FillRule.Nonzero };
            Brush polylineStrokeBrush = null == _polylineStrokeBrush ? new SolidColorBrush(Color.FromRgb(255, 255, 255)) : _polylineStrokeBrush;


            foreach (var pathInfo in model)
            {
                // 我們可以根據 EntityType 來決定顏色和線寬，這裡先簡化
                Brush strokeBrush = Brushes.DarkSlateGray;

                // 只有封閉的多段線會被當作填充區域處理
                if (pathInfo.EntityType == DxfEntityType.LwPolyline && pathInfo.IsClosed)
                {
                    var pathFigure = CreatePathFigureFromPathInfo(pathInfo, originPos.X, originPos.Y);
                    polylineCompositeGeometry.Figures.Add(pathFigure);
                }
                else
                {
                    // 其他所有圖形都作為獨立線條繪製
                    var pathFigure = CreatePathFigureFromPathInfo(pathInfo, originPos.X, originPos.Y);
                    var geometry = new PathGeometry(new[] { pathFigure });
                    geometry.Freeze();
                    DxfDrawables.Add(new DxfDrawable(geometry, strokeBrush, DrawThick));
                }
            }

            if (polylineCompositeGeometry.Figures.Any())
            {
                polylineCompositeGeometry.Freeze();
                DxfDrawables.Add(new DxfDrawable(polylineCompositeGeometry, Brushes.Black, DrawThick));
            }

            DxfBounds = DxfDrawables.GetBounds();
            BoundL = DxfBounds.Left;
            BoundT = DxfBounds.Top;
            BoundR = DxfBounds.Right;
            BoundB = DxfBounds.Bottom;
            OnPropertyChanged(nameof(DxfBounds));
        }

        private void ZoomAtCenter(double zoomFactor)
        {
            if (Scale <= 0) return;

            // 使用 Viewport 的中心點作為縮放基準
            Point zoomCenter = new Point(ViewportWidth / 2.0, ViewportHeight / 2.0);

            double oldScale = this.Scale;
            double newScale = oldScale * zoomFactor;
            this.Scale = newScale;

            // 套用與滑鼠滾輪完全相同的置中算法
            double scaleRatio = newScale / oldScale;
            this.TranslatePos = new Point( zoomCenter.X - (zoomCenter.X - this.TranslatePos.X) * scaleRatio, zoomCenter.Y - (zoomCenter.Y - this.TranslatePos.Y) * scaleRatio);
        }

        private void ResetView()
        {
            Scale = -1.0;
            TranslatePos = new Point(0,0);
        }


        /// <summary>
        /// 從我們的純資料模型 DxfPathInfo 建立 WPF 的 PathFigure。
        /// 這個方法是現在唯一的轉換核心。
        /// </summary>
        private PathFigure CreatePathFigureFromPathInfo(DxfPathInfo pathInfo, double offsetX, double offsetY)
        {
            if (!pathInfo.Vertices.Any()) return new PathFigure();

            var startVertex = pathInfo.Vertices[0];
            var startPoint = new Point(startVertex.X - offsetX, -(startVertex.Y - offsetY));
            var pathFigure = new PathFigure { StartPoint = startPoint, IsClosed = pathInfo.IsClosed };

            for (int i = 0; i < pathInfo.Vertices.Count; i++)
            {
                var currentVertex = pathInfo.Vertices[i];
                var endVertex = (i + 1 < pathInfo.Vertices.Count) ? pathInfo.Vertices[i + 1] : pathInfo.Vertices[0];

                var p2 = new Point(endVertex.X - offsetX, -(endVertex.Y - offsetY));

                if (Math.Abs(currentVertex.Bulge) > 1e-6) // 檢查 Bulge 是否有效
                {
                    // 如果 Bulge 不為 0，則計算弧線
                    var p1 = new Point(currentVertex.X - offsetX, -(currentVertex.Y - offsetY));

                    double bulge = currentVertex.Bulge;
                    double angle = Math.Atan(bulge) * 4;
                    double chordLength = (p2 - p1).Length;

                    // 避免因 chordLength 或 angle 過小而除以零
                    if (Math.Abs(chordLength) < 1e-9 || Math.Abs(Math.Sin(angle / 2.0)) < 1e-9)
                    {
                        pathFigure.Segments.Add(new LineSegment(p2, true));
                        continue;
                    }

                    double radius = (chordLength / 2.0) / Math.Sin(angle / 2.0);

                    pathFigure.Segments.Add(new ArcSegment
                    {
                        Point = p2,
                        Size = new Size(Math.Abs(radius), Math.Abs(radius)),
                        IsLargeArc = Math.Abs(angle) > Math.PI,
                        SweepDirection = bulge > 0 ? SweepDirection.Counterclockwise : SweepDirection.Clockwise
                    });
                }
                else if (i + 1 < pathInfo.Vertices.Count || (pathInfo.IsClosed && i + 1 == pathInfo.Vertices.Count))
                {
                    // 如果 Bulge 為 0，則為直線
                    // 對於最後一個頂點，只有在路徑封閉時才需要連接回起點
                    if (i + 1 < pathInfo.Vertices.Count)
                    {
                        pathFigure.Segments.Add(new LineSegment(p2, true));
                    }
                    // 注意: 對於封閉路徑，最後一個頂點到第一個頂點的連接由 PathFigure.IsClosed=true 自動處理，
                    // 不需要手動添加最後一條線段。
                }
            }

            return pathFigure;
        }

        public RelayCommand ZoomInCommand { get; }
        public RelayCommand ZoomOutCommand { get; }
        public RelayCommand LoadDXForgCommand { get; }
        public RelayCommand LoadDXFCommand { get; }
        public RelayCommand ResetViewCommand { get; }
    }
}
