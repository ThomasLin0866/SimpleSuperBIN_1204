using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Win_SuperBBase_DLL.DeviceTask;

namespace SimpleSuperbIN_472.FlowControl
{
    public class FlowTask : IDeviceTask
    {
        #region Fields

        private readonly TimeSpan _waitTimeout;

        #endregion

        #region Properties

        public FlowControlTaskCommand Action { get; }
        public string Description { get; }
        public double TakeTime { get; set; }
        public DeviceTaskType TaskType => DeviceTaskType.FlowControl;
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;

        #endregion

        public FlowTask(
            FlowControlTaskCommand action, 
            string description = "",
            TimeSpan waitTimeout = default)
        {
            Action = action;
            Description = string.IsNullOrEmpty(description)
                ? $"{action}" : description;
            _waitTimeout = waitTimeout == default ? TimeSpan.FromMilliseconds(1000) : waitTimeout;
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            bool isSuccess = false;
            string message = "Done";
            try
            {
                int ms = (int)Math.Max(0, _waitTimeout.TotalMilliseconds);

                switch (Action)
                {
                    case FlowControlTaskCommand.Reset:
                    case FlowControlTaskCommand.Start:
                    case FlowControlTaskCommand.Stop:
                    case FlowControlTaskCommand.Delay:
                        var delayTask = new DelayTask(ms, $"{Action} Delay {ms} ms");
                        await delayTask.ExecuteAsync(token);
                        break;
                    default:
                        message = $"Unknown action: {Action}";
                        break;
                }
                isSuccess = true;
            }
            catch (OperationCanceledException)
            {
                message = "Canceled";
                throw;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                throw;
            }
            finally
            {
                TakeTime = sw.Elapsed.TotalMilliseconds;
                OnTaskCompleted(isSuccess, message);
            }
        }

        protected virtual void OnTaskCompleted(bool isSuccess, string errorMessage)
        {
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(isSuccess, errorMessage));
        }
    }

    public sealed class DelayTask : IDeviceTask
    {
        public DeviceTaskType TaskType => DeviceTaskType.FlowControl;
        public string Description { get; private set; }
        public double TakeTime { get; set; }
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;

        private readonly int _ms;
        public DelayTask(int ms, string desc = null)
        {
            _ms = ms < 0 ? 0 : ms;
            Description = desc ?? $"Delay {_ms} ms";
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                await Task.Delay(_ms, token);
                TakeTime = sw.Elapsed.TotalMilliseconds;
                TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(true, "Done"));
            }
            catch (OperationCanceledException)
            {
                TakeTime = sw.Elapsed.TotalMilliseconds;
                TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(false, "Canceled"));
                throw;
            }
        }
    }
}
