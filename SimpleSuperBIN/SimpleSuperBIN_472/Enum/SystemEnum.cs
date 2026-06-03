namespace SimpleSuperbIN_472.Enum
{
    public class SystemEnum
    {
        public enum InitStage
        {
            None,
            StartingFlowControl,
            InitializingModules,
            EnqueueInitializeRecipe,
            WaitingInitializeRecipe,
            Completed,
            Failed
        }
    }
}
