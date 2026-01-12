using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;

namespace SimpleSuperbIN_472.Model
{
    public enum LaserControlType : int
    {
        Disabled,
        GalvoScanner,
        FixedBeam
    }

    public class RecipeManager
    {
        public RecipeManager() { }

        public int Index { get; set; } = 0;

        public double ChuckOffsetX { get; set; } = 0.0;
        public double ChuckOffsetY { get; set; } = 0.0;

        public LaserControlType LaserControl { get; set; } = LaserControlType.Disabled;

        public LaserSettingModel LaserSettingName { get; set; } = new LaserSettingModel();

        public string RecipeName { get; set; } = string.Empty;

        public ObservableCollection<DxfPathInfo> RecipeDxfPathInfos { get; set; } = new ObservableCollection<DxfPathInfo>();
    }


    public class WaferPathGenerator
    {
        public static ObservableCollection<Point> GenerateCenterSnakePath(double pitchX = 10.0, double pitchY = 10.0, double waferDiameter = 200.0)
        {
            var path = new ObservableCollection<Point>();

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
    }

}
