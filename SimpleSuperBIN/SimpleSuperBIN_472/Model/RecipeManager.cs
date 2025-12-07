using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Win_SuperBBase_DLL.Model;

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

        public string LaserSettingName { get; set; } = string.Empty;

        public string RecipeName { get; set; } = string.Empty;

        public ObservableCollection<DxfPathInfo> RecipeDxfPathInfos { get; set; } = new ObservableCollection<DxfPathInfo>();
    }


    public class WaferPathGenerator
    {
        public static ObservableCollection<Point> GenerateCenterSnakePath(double stampSize = 10.0, double waferDiameter = 200.0)
        {
            var path = new ObservableCollection<Point>();

            double waferRadius = waferDiameter / 2.0;
            double halfStamp = stampSize / 2.0;

            // 計算最大偏移量
            double maxOffset = waferRadius - halfStamp;

            // Step 1: 先從中心展開，生成所有合法座標
            var rows = new Dictionary<double, List<Point>>();

            // Y座標：從0開始，交替正負
            var yOffsets = new List<double> { 0 };
            for (int i = 1; i <= (int)(maxOffset / stampSize); i++)
            {
                yOffsets.Add(i * stampSize);
                yOffsets.Add(-i * stampSize);
            }

            foreach (var y in yOffsets)
            {
                var rowPoints = new List<Point>();

                // X座標：從0開始，交替正負
                var xOffsets = new List<double> { 0 };
                for (int i = 1; i <= (int)(maxOffset / stampSize); i++)
                {
                    xOffsets.Add(i * stampSize);
                    xOffsets.Add(-i * stampSize);
                }

                foreach (var x in xOffsets)
                {
                    // 檢查四角是否在 Wafer 內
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
