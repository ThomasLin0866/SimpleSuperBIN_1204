using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Win_SuperBBase_DLL.DeviceTask;

namespace SimpleSuperBIN_472.FlowControl
{
    public class FlowControl
    {
        public event Action<IDeviceTask> TaskStarted;
        public event Action<IDeviceTask> TaskCompleted;
        public event Action<IDeviceTask, Exception> TaskFailed;

        private readonly Queue<IDeviceTask> _tasks = new Queue<IDeviceTask>();
        private bool _isRunning = false;

        public void AddTask(IDeviceTask task) => _tasks.Enqueue(task);

        public async Task StartAsync()
        {
            _isRunning = true;
            while (_tasks.Count > 0 && _isRunning)
            {
                var task = _tasks.Dequeue();
                try
                {
                    TaskStarted?.Invoke(task);
                    await task.ExecuteAsync();
                    TaskCompleted?.Invoke(task);
                }
                catch (Exception ex)
                {
                    TaskFailed?.Invoke(task, ex);
                    // 若遇到錯誤是否繼續執行下一個任務，可依需求決定
                    // break; // 若要遇錯即停，可加這行
                    break;
                }
            }
            _isRunning = false;
        }

        public void Stop() => _isRunning = false;
        public void Clear() => _tasks.Clear();
    }
}

