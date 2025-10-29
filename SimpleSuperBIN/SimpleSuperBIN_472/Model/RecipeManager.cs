using System.Collections.ObjectModel;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperBIN_472.Model
{
    public enum LaserControlType : int
    {
        Disabled,
        Galvo,
        FixeBeam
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
}
