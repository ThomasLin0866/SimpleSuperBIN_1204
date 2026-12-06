using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Win_SuperBBase_DLL.DeviceTask;

namespace SimpleSuperbIN_472.FlowControl
{
    /// <summary>排入佇列後，輪到它時才執行一個動作（例如寫入 RecipeTrace 的開始／結束記錄）。</summary>
    public sealed class ActionTask : IDeviceTask
    {
        private readonly Action _action;

        public DeviceTaskType TaskType => DeviceTaskType.FlowControl;
        public string Description { get; }
        public double TakeTime { get; set; }
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;

        public ActionTask(Action action, string description)
        {
            _action = action;
            Description = description;
        }

        public Task ExecuteAsync(CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            token.ThrowIfCancellationRequested();
            try
            {
                _action?.Invoke();
            }
            finally
            {
                TakeTime = sw.Elapsed.TotalMilliseconds;
            }
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(true, "Done"));
            return Task.CompletedTask;
        }
    }
}
