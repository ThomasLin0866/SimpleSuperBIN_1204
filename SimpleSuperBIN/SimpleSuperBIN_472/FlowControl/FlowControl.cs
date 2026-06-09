using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Win_ACSController_472.Model;
using Win_EnergyMax_DLL.Model;
using Win_LaserControl_DLL.Model;
using Win_RemoteControl_DLL.Model;
using Win_SuperBBase_DLL.DeviceTask;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472.FlowControl
{
    public class TaskFlowControl
    {
        public TaskFlowControl(IMessenger messenger = null)
        {
            _Messenger = messenger ?? WeakReferenceMessenger.Default;
        }

        #region Fields

        private readonly IMessenger _Messenger;
        private readonly ConcurrentQueue<IDeviceTask> _tasks = new ConcurrentQueue<IDeviceTask>();
        private CancellationTokenSource _cts;

        private volatile bool _isRunning = false;
        private bool _isPaused = false;
        private bool _IsBusy = false;

        private IDeviceTask _currentTask;
        private int _QueueTaskCount = 0;
        private int _FinishedTaskCount = 0;

        #endregion

        #region Properties

        public event Action<IDeviceTask> TaskStarted;
        public event Action<IDeviceTask> TaskCompleted;
        public event Action<IDeviceTask, Exception> TaskFailed;

        public bool IsRunning => _isRunning;
        public bool IsPaused => _isPaused;
        public bool IsBusy => _IsBusy;

        public int FinishedTaskCount => _FinishedTaskCount;
        public int QueueTaskCount => _QueueTaskCount;
        public IDeviceTask CurrentTask => _currentTask;

        #endregion

        public void AddTask(IDeviceTask task)
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "FlowControl", $"AddTask", $"{task.Description}, {task.TaskType.ToString()}"));
            _tasks.Enqueue(task);
            Interlocked.Increment(ref _QueueTaskCount);
        }

        public async Task StartAsync(CancellationToken? externalToken = null)
        {
            if (_isRunning)
                return;

            _Messenger?.Send(new LogMessage(
                LogSource.SYS,
                "FlowControl",
                "StartAsync",
                "FlowControl StartAsync"));

            _isPaused = false;
            _isRunning = true;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken ?? CancellationToken.None);
            Interlocked.Exchange(ref _FinishedTaskCount, 0);

            try
            {
                while (_isRunning && !_cts.Token.IsCancellationRequested)
                {
                    if (!_tasks.TryDequeue(out var task))
                    {
                        await Task.Delay(10, _cts.Token);
                        continue;
                    }

                    await Task.Delay(10, _cts.Token);
                    _IsBusy = true;
                    _currentTask = task;

                    var subScribe = SubscribeTaskCompleted(task);
                    if (!subScribe)
                    {
                        Debug.WriteLine($"Failed to subscribe TaskCompleted for task {task.Description}, {task.TaskType}");
                        _IsBusy = false;
                        _currentTask = null;
                        continue;
                    }

                    try
                    {
                        TaskStarted?.Invoke(task);
                        await task.ExecuteAsync(_cts.Token);
                        TaskCompleted?.Invoke(task);
                    }
                    catch (OperationCanceledException)
                    {
                        TaskFailed?.Invoke(task, null);
                        Debug.WriteLine($"Task {task.TaskType} Cancel");
                        break;
                    }
                    catch (Exception ex)
                    {
                        TaskFailed?.Invoke(task, ex);
                        Debug.WriteLine($"Task {task.TaskType} Exception : {ex.Message}");
                    }
                    finally
                    {
                        UnsubscribeTaskCompleted(task);
                    }

                    while (_isPaused && _isRunning && !_cts.Token.IsCancellationRequested)
                    {
                        await Task.Delay(10, _cts.Token);
                    }

                    Interlocked.Increment(ref _FinishedTaskCount);

                    _Messenger?.Send(new TaskFlowControlMessage(
                        "TaskFlowControl",
                        FlowControlTaskCommand.UpgradeProcess,
                        new Dictionary<string, string>
                        {
                    { "FinishedTaskCount", _FinishedTaskCount.ToString() },
                    { "QueueTaskCount", _QueueTaskCount.ToString() }
                        }));

                    if (task is FlowTask fcTaskExtra &&
                        fcTaskExtra.Action == FlowControlTaskCommand.Reset)
                    {
                        Interlocked.Exchange(ref _FinishedTaskCount, 0);
                        Interlocked.Exchange(ref _QueueTaskCount, 0);
                    }

                    _IsBusy = false;
                    _currentTask = null;
                }
            }
            catch (OperationCanceledException)
            {
                // 正常 Stop / Abort / App shutdown，不視為錯誤
                Debug.WriteLine("FlowControl StartAsync canceled.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FlowControl StartAsync Exception: {ex.Message}");
                throw;
            }
            finally
            {
                _IsBusy = false;
                _currentTask = null;
                _isRunning = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        public async Task StartAsync_Backup(CancellationToken? externalToken = null)
        {
            if (_isRunning)
                return;

            _Messenger?.Send(new LogMessage(LogSource.SYS, "FlowControl", "StartAsync", "FlowControl StartAsync"));
            _isPaused = false;
            _isRunning = true;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken ?? CancellationToken.None);
            Interlocked.Exchange(ref _FinishedTaskCount, 0);

            while (_isRunning && !_cts.Token.IsCancellationRequested)
            {
                if (!_tasks.TryDequeue(out var task))
                {
                    await Task.Delay(10, _cts.Token);
                    continue;
                }

                await Task.Delay(10, _cts.Token);
                _IsBusy = true;
                _currentTask = task;

                var subScribe = SubscribeTaskCompleted(task);
                if (!subScribe)
                {
                    Debug.WriteLine($"Failed to subscribe TaskCompleted for task {task.Description}, {task.TaskType.ToString()}");
                    _IsBusy = false;
                    _currentTask = null;
                    continue;
                }

                try
                {
                    TaskStarted?.Invoke(task);
                    await task.ExecuteAsync(_cts.Token);
                    TaskCompleted?.Invoke(task);
                }
                catch (OperationCanceledException)
                {
                    TaskFailed?.Invoke(task, null);
                    Debug.WriteLine($"Task {task.TaskType.ToString()} Cancel");
                    break;
                }
                catch (Exception ex)
                {
                    TaskFailed?.Invoke(task, ex);
                    Debug.WriteLine($"Task {task.TaskType.ToString()} Exception : {ex.Message}");
                }
                finally
                {
                    UnsubscribeTaskCompleted(task);
                }

                while (_isPaused && _isRunning && !_cts.Token.IsCancellationRequested)
                {
                    await Task.Delay(10, _cts.Token);
                }

                Interlocked.Increment(ref _FinishedTaskCount);

                _Messenger?.Send(new TaskFlowControlMessage("TaskFlowControl", FlowControlTaskCommand.UpgradeProcess,
                    new Dictionary<string, string>
                    {
                { "FinishedTaskCount", _FinishedTaskCount.ToString() },
                { "QueueTaskCount", _QueueTaskCount.ToString() }
                    }));

                if (task is FlowTask fcTaskExtra)
                {
                    if (fcTaskExtra.Action == FlowControlTaskCommand.Reset)
                    {
                        Interlocked.Exchange(ref _FinishedTaskCount, 0);
                        Interlocked.Exchange(ref _QueueTaskCount, 0);
                    }
                }

                _IsBusy = false;
            }

            _currentTask = null;
            _isRunning = false;
            _cts?.Dispose();
            _cts = null;
        }

        private bool SubscribeTaskCompleted(IDeviceTask task)
        {
            try
            {
                if (null == task)
                {
                    Debug.WriteLine($"SubscribeTaskCompleted failed : task is null");
                    return false;
                }
                switch (task.TaskType)
                {
                    case DeviceTaskType.Motion:
                        if (task is AcsMoveTask acsMoveTask)
                            acsMoveTask.TaskCompleted += OnTaskCompleted;
                        if (task is AcsRunBufferTask acsRunBufferTask)
                            acsRunBufferTask.TaskCompleted += OnTaskCompleted;
                        break;
                    case DeviceTaskType.Laser:
                        if (task is LaserTask lcTask)
                            lcTask.TaskCompleted += OnTaskCompleted;
                        break;
                    case DeviceTaskType.RemoteControl:
                        if (task is RemoteControlRecipeTask rcTask)
                            rcTask.TaskCompleted += OnTaskCompleted;
                        break;
                    case DeviceTaskType.EnergyMax:
                        if (task is EnergyMaxTask emTask)
                            emTask.TaskCompleted += OnTaskCompleted;
                        break;
                    case DeviceTaskType.FlowControl:
                        if (task is FlowTask fcTask)
                            fcTask.TaskCompleted += OnTaskCompleted;
                        break;
                        // Vision / LighControl / BeamView 目前無需訂閱
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SubscribeTaskCompleted Exception : {ex.Message}");
                return false;
            }
            return true;
        }

        private void UnsubscribeTaskCompleted(IDeviceTask task)
        {
            switch (task.TaskType)
            {
                case DeviceTaskType.Motion:
                    if (task is AcsMoveTask acsMoveTask)
                        acsMoveTask.TaskCompleted -= OnTaskCompleted;
                    if (task is AcsRunBufferTask acsRunBufferTask)
                        acsRunBufferTask.TaskCompleted -= OnTaskCompleted;
                    break;
                case DeviceTaskType.Laser:
                    if (task is LaserTask lcTask)
                        lcTask.TaskCompleted -= OnTaskCompleted;
                    break;
                case DeviceTaskType.RemoteControl:
                    if (task is RemoteControlRecipeTask rcTask)
                        rcTask.TaskCompleted -= OnTaskCompleted;
                    break;
                case DeviceTaskType.EnergyMax:
                    if (task is EnergyMaxTask emTask)
                        emTask.TaskCompleted -= OnTaskCompleted;
                    break;
                case DeviceTaskType.FlowControl:
                    if (task is FlowTask fcTask)
                        fcTask.TaskCompleted -= OnTaskCompleted;
                    break;
            }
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
            Interlocked.Exchange(ref _QueueTaskCount, 0);
            Interlocked.Exchange(ref _FinishedTaskCount, 0);
            _cts?.Cancel();
            while (_tasks.TryDequeue(out _)) { }
        }

        public void Abort()
        {
            _Messenger?.Send(new LogMessage(LogSource.SYS, "Task", $"FlowControl Abort", $"FlowControl Abort"));
            _isPaused = false;
            _isRunning = false;
            _IsBusy = false;
            Interlocked.Exchange(ref _QueueTaskCount, 0);
            Interlocked.Exchange(ref _FinishedTaskCount, 0);
            _cts?.Cancel();
            while (_tasks.TryDequeue(out _)) { }
        }

        public void Clear()
        {
            while (_tasks.TryDequeue(out _)) { }
        }

        public DeviceTaskType? NextTaskType
        {
            get
            {
                if (_tasks.TryPeek(out var t)) return t.TaskType;
                return null;
            }
        }

        public string NextTaskDescription
        {
            get
            {
                if (_tasks.TryPeek(out var t)) return t.Description;
                return null;
            }
        }

        public IReadOnlyList<IDeviceTask> PendingTasks => _tasks.ToArray();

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
            if (sender is AcsMoveTask acsSender)
            {
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                msgData.Add("Axis", acsSender.Axis.ToString());
                msgData.Add("Action", acsSender.Action.ToString());
                msgData.Add("Position", acsSender.Position.ToString());
                msgData.Add("DependencyAxis", acsSender.DependencyAxis.ToString());
                msgData.Add("DependencyPosition", acsSender.DependencyPosition.ToString());
                msgData.Add("TakeTime", acsSender.TakeTime.ToString());
                _Messenger?.Send(new ACSTaskCommandMessage("ACSController", acsSender.Action, msgData));
            }
            if (sender is AcsRunBufferTask acsRunBufferSender)
            {
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                msgData.Add("ProgramBuffer", acsRunBufferSender.ProgramBuffer.ToString());
                _Messenger?.Send(new ACSTaskCommandMessage("ACSController", MotionTaskCommand.Run_Buffer, msgData));
            }
            if (sender is FlowTask fcSender)
            {
                msgData.Add("Action", fcSender.Action.ToString());
                msgData.Add("IsSuccess", e.IsSuccess.ToString());
                _Messenger?.Send(new TaskFlowControlMessage("FlowControl", fcSender.Action, msgData));
            }
        }
    }
}

