using System.Collections.Generic;
using System.Windows.Markup;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.Recipes
{
    [ContentProperty("Steps")]
    public class RecipeDefinition
    {
        public string Name { get; set; }
        public string Version { get; set; }

        public List<RecipeStep> Steps { get; private set; }

        public RecipeDefinition()
        {
            Version = "1.0";
            Steps = new List<RecipeStep>();
        }
    }

    public abstract class RecipeStep : NotifyObjectBase
    {
        public virtual IEnumerable<string> Validate(RecipeRuntimeContext ctx)
        {
            yield break;
        }

        public abstract IEnumerable<Win_SuperBBase_DLL.DeviceTask.IDeviceTask> BuildTasks(RecipeRuntimeContext ctx);
    }
}