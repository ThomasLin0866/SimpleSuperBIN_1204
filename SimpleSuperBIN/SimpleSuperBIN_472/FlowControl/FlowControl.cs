using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Win_EnergyMax_DLL.Model;
using Win_LaserControl_DLL.Model;
using Win_RemoteControl_DLL.Model;
using Win_SuperBBase_DLL.DeviceTask;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472.FlowControl
{
    public class TaskFlowControl
    {
        public TaskFlowControl()
        {

        }

        public TaskFlowControl(IMessenger messenger)
        {
            _Messenger = messenger;
        }

        private readonly IMessenger _Messenger;

        public event Action<IDeviceTask> TaskStarted;
        public event Action<IDeviceTask> TaskCompleted;
        public event Action<IDeviceTask, Exception> TaskFailed;

        private readonly Queue<IDeviceTask> _tasks = new Queue<IDeviceTask>();
        private bool _isRunning = false;
        public bool IsRunning => _isRunning;
        private CancellationTokenSource _cts;
        private bool _isPaused = false;
        public bool IsPaused => _isPaused;

        private bool _IsBusy = false;
        public bool IsBusy => _IsBusy;

        private IDeviceTask _currentTask;
        public IDeviceTask CurrentTask => _currentTask;

        public void AddTask(IDeviceTask task)
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl AddTask", $"{task.Description}, {task.TaskType.ToString()}"));
            _tasks.Enqueue(task);
        } 

        public async Task StartAsync(CancellationToken? externalToken = null)
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl StartAsync", $"FlowControl StartAsync"));
            _isPaused = false;
            _isRunning = true;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken ?? CancellationToken.None);

            while (_tasks.Count >= 0 && _isRunning && !_cts.Token.IsCancellationRequested)
            {
                if (_tasks.Count == 0)
                {
                    await Task.Delay(10, _cts.Token);
                    continue;
                }
                await Task.Delay(10, _cts.Token);
                Console.WriteLine($"_tasks.Count : {_tasks.Count}");
                _IsBusy = true;
                var task = _tasks.Dequeue();
                //_Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"{task.TaskType.ToString()}", $"{task.Description}"));
                _currentTask = task;
                try
                {
                    switch (task.TaskType)
                    {
                        case DeviceTaskType.Vision:
                            // 處理 Vision 任務（可加 log 或 UI 標示）
                            break;
                        case DeviceTaskType.Motion:
                            // 處理 Motion 任務
                            break;
                        case DeviceTaskType.LighControl:
                            break;
                        case DeviceTaskType.Laser:
                            if (task is LaserTask lcTask)
                            {
                                if (lcTask.Action == LaserTaskCommand.Attenuator)
                                    lcTask.TaskCompleted += OnTaskCompleted;
                            }
                            break;
                        // 其他類型...
                        case DeviceTaskType.RemoteControl:
                            if (task is RemoteControlRecipeTask rcTask1)
                            {
                                rcTask1.TaskCompleted += OnTaskCompleted;
                            }
                            break;
                        case DeviceTaskType.BeamView:
                            break;
                        case DeviceTaskType.EnergyMax:
                            if (task is EnergyMaxTask emTask)
                            {
                                emTask.TaskCompleted += OnTaskCompleted;
                            }
                            break;
                    }

                    TaskStarted?.Invoke(task);
                    await task.ExecuteAsync(_cts.Token);
                    if (task is RemoteControlRecipeTask rcTask2)
                    {
                        rcTask2.TaskCompleted -= OnTaskCompleted;
                    }
                    TaskCompleted?.Invoke(task);
                }
                catch (OperationCanceledException)
                {
                    // 任務被取消
                    TaskFailed?.Invoke(task, null);
                    break;
                }
                catch (Exception ex)
                {
                    TaskFailed?.Invoke(task, ex);
                    // 若遇到錯誤是否繼續執行下一個任務，可依需求決定
                    // break; // 若要遇錯即停，可加這行
                    break;
                }

                while (_isPaused && _isRunning && !_cts.Token.IsCancellationRequested)
                {
                    await Task.Delay(100, _cts.Token);
                    //await Task.Delay(100); // 等待 Resume
                }
                _IsBusy = false;
            }
            _currentTask = null;
            _isRunning = false;
            _tasks.Clear();
            _cts?.Dispose();
            _cts = null;
        }

        public void Pause()
        { 
            _isPaused = true;
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl Pause", $"FlowControl Pause"));
        }

        public void Resume() 
        {
            _isPaused = false;
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl Resume", $"FlowControl Resume"));
        }

        public void Stop()
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl Stop", $"FlowControl Stop"));
            _isPaused = false;
            _isRunning = false;
            _cts?.Cancel();
        }

        public void Abort()
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl Abort", $"FlowControl Abort"));
            _isPaused = false;
            _isRunning = false;
            _cts?.Cancel();
        }

        public void Clear() => _tasks.Clear();

        public DeviceTaskType? NextTaskType
        {
            get
            {
                if (_tasks.Count > 0)
                    return _tasks.Peek().TaskType;
                return null;
            }
        }

        public string NextTaskDescription
        {
            get
            {
                if (_tasks.Count > 0)
                    return _tasks.Peek().Description;
                return null;
            }
        }

        public IReadOnlyList<IDeviceTask> PendingTasks
        {
            get
            {
                return _tasks.ToArray();
            }
        }

        private void OnTaskCompleted(object sender, TaskCompletedEventArgs e)
        {
            var msgData = new Dictionary<string, string>();
            if (sender is RemoteControlRecipeTask rcSender)
            {
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                _Messenger?.Send(new RemoteControlTaskCommandMessage("RemoteControl", rcSender.Action, msgData));
            }
            if (sender is EnergyMaxTask emSender)
            {
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                _Messenger?.Send(new EnergyMaxTaskCommandMessage("EnergyMax", emSender.Action, msgData));
            }
            if (sender is LaserTask lcSender)
            {
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                msgData.Add("Value", lcSender.Value.ToString());
                _Messenger?.Send(new LaserTaskCommandMessage("LaserControl", lcSender.Action, msgData));
            }
        }
    }
}

