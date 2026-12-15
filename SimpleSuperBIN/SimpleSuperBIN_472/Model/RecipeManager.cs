using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.Model
{
    public enum LaserControlType : int
    {
        Disabled,
        GalvoScanner,
        FixedBeam
    }

    public class SnakePathResult
    {
        public List<Point> Points { get; set; } = new List<Point>();
        public List<double> Attenuators { get; set; } = new List<double>();
    }

    public class SnakeRowResult : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "SnakeRowResult";
        public int RowIndex { get; set; }
        public double RowY { get; set; }
        public List<Point> Points { get; set; } = new List<Point>();

        public List<double> Attenuators { get; set; } = new List<double>();
        public double FirstAttenuator
        {
            get => (Attenuators != null && Attenuators.Count > 0) ? Attenuators[0] : 0;
            set
            {
                if (Attenuators == null)
                    Attenuators = new List<double>();
                if (Attenuators.Count == 0)
                    Attenuators.Add(value);
                else
                {
                    for (int i = 0; i < Attenuators.Count; i++)
                        Attenuators[i] = value;
                }
            }
        }

        [JsonIgnore]
        public Func<double, double> EnergyToAttenuatorFunc { get; set; }
        [JsonIgnore]
        public Func<bool> IsPFCEmptyFunc { get; set; }
        public List<double> Energies { get; set; } = new List<double>();
        public double FirstEnergy
        {
            get => (Energies != null && Energies.Count > 0) ? Energies[0] : 0;
            set
            {
                if (Energies == null) Energies = new List<double>();
                if (Energies.Count == 0) Energies.Add(value);
                else
                {
                    for (int i = 0; i < Energies.Count; i++)
                        Energies[i] = value;
                }
                if (EnergyToAttenuatorFunc != null)
                {
                    double att = EnergyToAttenuatorFunc(value);
                    // Energy 經 UI 修改且 PFC 為空時，換算會回傳 0；標記此列為無效，Attenuator 以紅色顯示 0
                    IsAttenuatorInvalid = value > 0 && (IsPFCEmptyFunc?.Invoke() == true);
                    if (Attenuators == null) Attenuators = new List<double>();
                    if (Attenuators.Count == 0) Attenuators.Add(att);
                    else for (int i = 0; i < Attenuators.Count; i++) Attenuators[i] = att;
                    OnPropertyChanged(nameof(FirstAttenuator));
                }
            }
        }

        private bool _isAttenuatorInvalid = false;
        [JsonIgnore]
        public bool IsAttenuatorInvalid
        {
            get => _isAttenuatorInvalid;
            set => SetProperty(ref _isAttenuatorInvalid, value);
        }

        public List<int> BurstCounts { get; set; } = new List<int>();
        public int FirstBurstCount
        {
            get => (BurstCounts != null && BurstCounts.Count > 0) ? BurstCounts[0] : 0;
            set
            {
                if (BurstCounts == null)
                    BurstCounts = new List<int>();
                if (BurstCounts.Count == 0)
                    BurstCounts.Add(value);
                else
                {
                    for (int i = 0; i < BurstCounts.Count; i++)
                        BurstCounts[i] = value;
                }
            }
        }
        public double PitchX { get; set; }
        public double PitchY { get; set; }
        public double WaferDiameter { get; set; }

        private bool _isEnabled = true;
        // 舊 .para 沒有此欄位，反序列化時維持預設啟用
        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetProperty(ref _isEnabled, value);
        }
    }

    public class RecipeManager
    {
        public RecipeManager() { }

        public bool IsEnabled { get; set; } = true;

        public int Index { get; set; } = 0;

        public double ChuckOffsetX { get; set; } = 0.0;
        public double ChuckOffsetY { get; set; } = 0.0;

        public LaserControlType LaserControl { get; set; } = LaserControlType.Disabled;

        public LaserSettingModel LaserSettingName { get; set; } = new LaserSettingModel();

        public string RecipeName { get; set; } = string.Empty;

        public ObservableCollection<DxfPathInfo> RecipeDxfPathInfos { get; set; } = new ObservableCollection<DxfPathInfo>();
        public List<double> Attenuators { get; set; } = new List<double>();
        public List<double> Energies { get; set; } = new List<double>();
        public List<int> BurstCounts { get; set; } = new List<int>();
    }

    public class WaferPathGenerator
    {
        public static List<Point> GenerateCenterSnakePath(double pitchX = 10.0, double pitchY = 10.0, double waferDiameter = 200.0)
        {
            var path = new List<Point>();

            double waferRadius = waferDiameter / 2.0;
            double halfX = pitchX / 2.0;
            double halfY = pitchY / 2.0;

            // 計算最大偏移量
            double maxOffsetX = waferRadius - halfX;
            double maxOffsetY = waferRadius - halfY;

            // Step 1: 先從中心展開，生成所有合法座標
            var rows = new Dictionary<double, List<Point>>();

            // Y 座標：從 0 開始，交替正負，以 pitchY 為步距
            var yOffsets = new List<double> { 0 };
            int ySteps = (int)(maxOffsetY / pitchY);
            for (int i = 1; i <= ySteps; i++)
            {
                yOffsets.Add(i * pitchY);
                yOffsets.Add(-i * pitchY);
            }

            foreach (var y in yOffsets)
            {
                var rowPoints = new List<Point>();

                // X 座標：從 0 開始，交替正負，以 pitchX 為步距
                var xOffsets = new List<double> { 0 };
                int xSteps = (int)(maxOffsetX / pitchX);
                for (int i = 1; i <= xSteps; i++)
                {
                    xOffsets.Add(i * pitchX);
                    xOffsets.Add(-i * pitchX);
                }

                foreach (var x in xOffsets)
                {
                    // 檢查四角是否在 Wafer 內
                    var corners = new (double cx, double cy)[]
                    {
                        (x - halfX, y - halfY),
                        (x + halfX, y - halfY),
                        (x - halfX, y + halfY),
                        (x + halfX, y + halfY)
                    };

                    bool inside = true;
                    double r2 = waferRadius * waferRadius;
                    foreach (var corner in corners)
                    {
                        double d2 = corner.cx * corner.cx + corner.cy * corner.cy;
                        if (d2 > r2)
                        {
                            inside = false;
                            break;
                        }
                    }

                    if (inside)
                        rowPoints.Add(new Point(x, y));
                }

                if (rowPoints.Count > 0)
                    rows[y] = rowPoints;
            }

            // Step 2: 排序 Y 從負到正
            var sortedRows = rows.OrderBy(r => r.Key).ToList();

            // Step 3: 每行蛇行排序
            for (int i = 0; i < sortedRows.Count; i++)
            {
                var row = sortedRows[i].Value.OrderBy(p => p.X).ToList();
                if (i % 2 == 1)
                    row.Reverse(); // 奇數行反轉
                foreach (var p in row)
                    path.Add(p);
            }

            return path;
        }

        public static ObservableCollection<Point> GenerateMaxSnakePath(double stampSize = 10.0, double waferDiameter = 200.0)
        {
            var path = new ObservableCollection<Point>();
            double waferRadius = waferDiameter / 2.0;
            double halfStamp = stampSize / 2.0;
            double maxOffset = waferRadius - halfStamp;

            // Step 1: Generate all valid positions
            var rows = new Dictionary<double, List<Point>>();
            for (double y = -maxOffset; y <= maxOffset; y += stampSize)
            {
                var rowPoints = new List<Point>();
                for (double x = -maxOffset; x <= maxOffset; x += stampSize)
                {
                    // Check if all four corners are inside wafer
                    var corners = new (double cx, double cy)[]
                    {
                    (x - halfStamp, y - halfStamp),
                    (x + halfStamp, y - halfStamp),
                    (x - halfStamp, y + halfStamp),
                    (x + halfStamp, y + halfStamp)
                    };

                    bool inside = true;
                    foreach (var corner in corners)
                    {
                        if (corner.cx * corner.cx + corner.cy * corner.cy > waferRadius * waferRadius)
                        {
                            inside = false;
                            break;
                        }
                    }

                    if (inside)
                        rowPoints.Add(new Point(x, y));
                }

                if (rowPoints.Count > 0)
                    rows[y] = rowPoints;
            }

            // Step 2: Sort Y from bottom to top and apply snake pattern
            var sortedRows = rows.OrderBy(r => r.Key).ToList();
            for (int i = 0; i < sortedRows.Count; i++)
            {
                var row = sortedRows[i].Value.OrderBy(p => p.X).ToList();
                if (i % 2 == 1)
                    row.Reverse(); // Snake pattern
                foreach (var p in row)
                    path.Add(p);
            }

            return path;
        }

        public static SnakePathResult GenerateCenterSnakePathWithAttenuators(double pitchX = 10.0, double pitchY = 10.0, double waferDiameter = 200.0, double defaultAttenuator = 20.0)
        {
            // 1) 先用你現有邏輯產生 path
            var points = GenerateCenterSnakePath(pitchX, pitchY, waferDiameter);

            // 2) 預設 per-point Attenuators：全部填 default
            var atts = new List<double>(points.Count);
            for (int i = 0; i < points.Count; i++)
                atts.Add(defaultAttenuator);

            return new SnakePathResult
            {
                Points = points,
                Attenuators = atts
            };
        }

        public static List<SnakeRowResult> GenerateCenterSnakeRowsWithAttenuators(double pitchX = 10.0, double pitchY = 10.0, double waferDiameter = 200.0, double defaultAttenuator = 20.0, double defaultEnergy = 1.0, int defaultBurstCount = 1)
        {
            double waferRadius = waferDiameter / 2.0;
            double halfX = pitchX / 2.0;
            double halfY = pitchY / 2.0;

            double maxOffsetX = waferRadius - halfX;
            double maxOffsetY = waferRadius - halfY;

            // Step 1: 生成所有合法座標，依 y 分 row
            var rows = new Dictionary<double, List<Point>>();

            var yOffsets = new List<double> { 0 };
            int ySteps = (int)(maxOffsetY / pitchY);
            for (int i = 1; i <= ySteps; i++)
            {
                yOffsets.Add(i * pitchY);
                yOffsets.Add(-i * pitchY);
            }

            foreach (var y in yOffsets)
            {
                var rowPoints = new List<Point>();

                var xOffsets = new List<double> { 0 };
                int xSteps = (int)(maxOffsetX / pitchX);
                for (int i = 1; i <= xSteps; i++)
                {
                    xOffsets.Add(i * pitchX);
                    xOffsets.Add(-i * pitchX);
                }

                foreach (var x in xOffsets)
                {
                    // 四角都要在 wafer 內
                    var corners = new (double cx, double cy)[]
                    {
                        (x - halfX, y - halfY),
                        (x + halfX, y - halfY),
                        (x - halfX, y + halfY),
                        (x + halfX, y + halfY),
                    };

                    bool inside = true;
                    double r2 = waferRadius * waferRadius;
                    foreach (var c in corners)
                    {
                        double d2 = c.cx * c.cx + c.cy * c.cy;
                        if (d2 > r2) { inside = false; break; }
                    }

                    if (inside)
                        rowPoints.Add(new Point(x, y));
                }

                if (rowPoints.Count > 0)
                    rows[y] = rowPoints;
            }

            // Step 2: row 由下到上（y 小→大），符合你的需求
            var sortedRows = rows.OrderBy(r => r.Key).ToList();

            // Step 3: 每 row 變成一個加工單位（polyline）+ per-point Attenuators
            var results = new List<SnakeRowResult>(sortedRows.Count);
            for (int i = 0; i < sortedRows.Count; i++)
            {
                double rowY = sortedRows[i].Key;

                var pts = sortedRows[i].Value
                    .OrderBy(p => p.X)
                    .ToList();

                // 蛇行方向：奇數行反轉（沿用你現有邏輯）
                if (i % 2 == 1)
                    pts.Reverse();

                var atts = new List<double>(pts.Count);
                var energies = new List<double>(pts.Count);
                var burstCounts = new List<int>(pts.Count);
                for (int k = 0; k < pts.Count; k++)
                {
                    atts.Add(Math.Round(defaultAttenuator, 2));
                    energies.Add(Math.Round(defaultEnergy, 2));
                    burstCounts.Add(defaultBurstCount);
                }

                results.Add(new SnakeRowResult
                {
                    RowIndex = i,
                    RowY = rowY,
                    Points = pts,
                    Attenuators = atts,
                    Energies = energies,
                    BurstCounts = burstCounts,
                    PitchX = pitchX,
                    PitchY = pitchY,
                    WaferDiameter = waferDiameter
                });
            }

            return results;
        }
    }

}
