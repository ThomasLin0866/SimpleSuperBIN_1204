using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Win_ACSController_472.Model;
using Win_EnergyMax_DLL.Model;
using Win_LaserControl_DLL.Model;
using Win_RemoteControl_DLL.Model;
using Win_SuperBBase_DLL.DeviceTask;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472.FlowControl
{
    public enum FlowControlTaskCommand
    {
        Start,
        Stop,
        Reset,
        UpgradeProcess,
        Unknown = 3
    }

    public class TaskFlowControl
    {
        public TaskFlowControl(IMessenger messenger = null)
        {
            _Messenger = messenger ?? WeakReferenceMessenger.Default;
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

        private int _QueueTaskCount = 0;
        private int _FinishedTaskCount = 0;

        public void AddTask(IDeviceTask task)
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "FlowControl", $"AddTask", $"{task.Description}, {task.TaskType.ToString()}"));
            _tasks.Enqueue(task);
            _QueueTaskCount++;
        } 

        public async Task StartAsync(CancellationToken? externalToken = null)
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "FlowControl", $"StartAsync", $"FlowControl StartAsync"));
            _isPaused = false;
            _isRunning = true;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken ?? CancellationToken.None);
            _FinishedTaskCount = 0;

            while (_tasks.Count >= 0 && _isRunning && !_cts.Token.IsCancellationRequested)
            {
                if (_tasks.Count == 0)
                {
                    await Task.Delay(10, _cts.Token);
                    continue;
                }
                await Task.Delay(10, _cts.Token);
                //Debug.WriteLine($"_tasks.Count : {_tasks.Count}");
                _IsBusy = true;
                var task = _tasks.Dequeue();
                _currentTask = task;
                //Debug.WriteLine($"Dequeue {task.Description}");
                DateTime waitStopStart = DateTime.Now;
                try
                {
                    switch (task.TaskType)
                    {
                        case DeviceTaskType.Vision:
                            // 處理 Vision 任務（可加 log 或 UI 標示）
                            break;
                        case DeviceTaskType.Motion:
                            if (task is AcsMoveTask acsMoveTask)
                            {
                                acsMoveTask.TaskCompleted += OnTaskCompleted;
                            }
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
                            if (task is RemoteControlRecipeTask rcTask)
                            {
                                rcTask.TaskCompleted += OnTaskCompleted;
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
                        case DeviceTaskType.FlowControl:
                            if (task is FlowTask fcTask)
                            {
                                fcTask.TaskCompleted += OnTaskCompleted;
                            }
                            break;
                    }
                    TaskStarted?.Invoke(task);
                    await task.ExecuteAsync(_cts.Token);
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
                    Debug.WriteLine($"Task {task.TaskType.ToString()} Exception : {ex.Message}");
                    // 若遇到錯誤是否繼續執行下一個任務，可依需求決定
                    // break; // 若要遇錯即停，可加這行
                }
                //var waitStopTakeTime1 = DateTime.Now - waitStopStart;
                while (_isPaused && _isRunning && !_cts.Token.IsCancellationRequested)
                {
                    await Task.Delay(10, _cts.Token);
                }
                var waitStopTakeTime2 = DateTime.Now - waitStopStart;
                //if (waitStopTakeTime2.TotalMilliseconds > 290)
                    Debug.WriteLine($"{task.Description} : waitStopTakeTime2:{waitStopTakeTime2.TotalMilliseconds}");
                _FinishedTaskCount++;
                _Messenger?.Send(new TaskFlowControlMessage("TaskFlowControl", FlowControlTaskCommand.UpgradeProcess, new Dictionary<string, string> { { "FinishedTaskCount", _FinishedTaskCount.ToString() },{ "QueueTaskCount", _QueueTaskCount.ToString()} }));
                if (task is FlowTask fcTaskExtra)
                {
                    if (fcTaskExtra.Action == FlowControlTaskCommand.Reset)
                    {
                        _FinishedTaskCount = 0;
                        _QueueTaskCount = 0;
                    }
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
            _IsBusy = false;
            _QueueTaskCount = 0;
            _FinishedTaskCount = 0;
            _cts?.Cancel();
            _tasks.Clear();
        }

        public void Abort()
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl Abort", $"FlowControl Abort"));
            _isPaused = false;
            _isRunning = false;
            _IsBusy = false;
            _QueueTaskCount = 0;
            _FinishedTaskCount = 0;
            _cts?.Cancel();
            _tasks.Clear();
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
                rcSender.TaskCompleted -= OnTaskCompleted;
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                _Messenger?.Send(new RemoteControlTaskCommandMessage("RemoteControl", rcSender.Action, msgData));
            }
            if (sender is EnergyMaxTask emSender)
            {
                emSender.TaskCompleted -= OnTaskCompleted;
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                _Messenger?.Send(new EnergyMaxTaskCommandMessage("EnergyMax", emSender.Action, msgData));
            }
            if (sender is LaserTask lcSender)
            {
                lcSender.TaskCompleted -= OnTaskCompleted;
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                msgData.Add("Value", lcSender.Value.ToString());
                _Messenger?.Send(new LaserTaskCommandMessage("LaserControl", lcSender.Action, msgData));
            }
            if (sender is AcsMoveTask acsSender)
            {
                acsSender.TaskCompleted -= OnTaskCompleted;
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                msgData.Add("Axis", acsSender.Axis.ToString());
                msgData.Add("Action", acsSender.Action.ToString());
                msgData.Add("Position", acsSender.Position.ToString());
                msgData.Add("DependencyAxis", acsSender.DependencyAxis.ToString());
                msgData.Add("DependencyPosition", acsSender.DependencyPosition.ToString());
                msgData.Add("TakeTime", acsSender.TakeTime.ToString());
                _Messenger?.Send(new ACSTaskCommandMessage("ACSController", acsSender.Action, msgData));
            }
            if (sender is FlowTask fcSender)
            {
                fcSender.TaskCompleted -= OnTaskCompleted;
                msgData.Add("Action", fcSender.Action.ToString());
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                _Messenger?.Send(new TaskFlowControlMessage("FlowControl", fcSender.Action, msgData));
            }
        }
    }

    public class FlowTask : IDeviceTask
    {
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;
        public FlowControlTaskCommand Action { get; }
        public DeviceTaskType TaskType => DeviceTaskType.FlowControl;
        public string Description { get; private set; }
        public double TakeTime { get; set; }
        public int WaitTime { get; private set; } = 1000;

        public FlowTask(FlowControlTaskCommand action, string description = "", int waitTime = 1000)
        {
            Action = action;
            Description = description;
            WaitTime = waitTime;
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            bool isSuccess = false;
            string message = "Done";
            try
            {
                switch (Action)
                {
                    case FlowControlTaskCommand.Reset:
                        Description = "Flow Control Reset Task";
                        // 執行 Reset 任務的邏輯
                        await Task.Delay(WaitTime, token); // 模擬任務執行時間
                        break;
                    case FlowControlTaskCommand.Start:
                        Description = "Flow Control Start Task";
                        // 執行 Reset 任務的邏輯
                        await Task.Delay(WaitTime, token); // 模擬任務執行時間
                        break;
                    case FlowControlTaskCommand.Stop:
                        Description = "Flow Control Stop Task";
                        // 執行 Reset 任務的邏輯
                        await Task.Delay(WaitTime, token); // 模擬任務執行時間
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

    public class TaskFlowControlMessage : BaseDeviceTaskCommandMessage
    {
        public TaskFlowControlMessage(string sourceModule, FlowControlTaskCommand taskCommand, Dictionary<string, string> parameters = null) : base(sourceModule)
        {
            Instruction = taskCommand;
            if (parameters != null) Parameters = parameters;
        }
        public FlowControlTaskCommand Instruction { get; }
        public override string CommandType => "FlowControlTaskCommand";
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>();
    }
}

