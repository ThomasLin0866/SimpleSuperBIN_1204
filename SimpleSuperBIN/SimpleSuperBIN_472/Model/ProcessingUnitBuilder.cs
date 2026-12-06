using IxMilia.Dxf.Entities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;

namespace SimpleSuperbIN_472.Model
{
    public static class ProcessingUnitBuilder
    {
        public static DxfPathInfo BuildPolylinePathInfo(List<Point> pts, string layerName, Color? color = null)
        {
            if (pts == null || pts.Count < 2) return null;

            return new DxfPathInfo
            {
                EntityType = DxfEntityType.LwPolyline,
                LayerName = layerName,
                Vertices = pts.Select(p => new DxfPathVertex(p.X, p.Y)).ToList(),
                IsClosed = false,
                ResolvedColor = color ?? Colors.White
            };
        }

        public static ObservableCollection<RecipeManager> BuildRowUnitsAsRecipeManagers(
            List<SnakeRowResult> rows,
            LaserSettingModel laserSetting,
            string recipeName,
            LaserControlType laserControlType = LaserControlType.FixedBeam)
        {
            var list = new ObservableCollection<RecipeManager>();
            if (rows == null) return list;

            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var pathInfo = BuildPolylinePathInfo(row.Points, layerName: $"Row{i:00}_Snake");
                pathInfo.Index = i + 1;
                pathInfo.Handle = (ulong)(pathInfo.Index);
                pathInfo.EntityType = DxfEntityType.LwPolyline;

                var rm = new RecipeManager
                {
                    Index = pathInfo.Index,
                    IsEnabled = row.IsEnabled,
                    LaserControl = laserControlType,
                    LaserSettingName = laserSetting,
                    RecipeName = recipeName,
                    RecipeDxfPathInfos = new ObservableCollection<DxfPathInfo> { pathInfo },
                    Attenuators = row.Attenuators,
                    Energies = row.Energies,
                    BurstCounts = row.BurstCounts
                };

                list.Add(rm);
            }

            return list;
        }
    }
}
