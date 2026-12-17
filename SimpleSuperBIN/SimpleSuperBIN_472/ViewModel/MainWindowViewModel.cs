using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using IxMilia.Dxf;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using SimpleSuperbIN_472.Configuration;
using SimpleSuperbIN_472.Data;
using SimpleSuperbIN_472.FlowControl;
using SimpleSuperbIN_472.Model;
using SimpleSuperbIN_472.Module;
using SimpleSuperbIN_472.Recipes;
using SimpleSuperbIN_472.View;
using SimpleSuperbIN_472.ViewModel.ControlModel;
using SimpleSuperbIN_DLL.Enum;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Win_ACSController_472.Adapt;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_ACSController_472.Service;
using Win_ACSController_472.ViewModel.ControlModel;
using Win_BeamView_DLL.Model;
using Win_BeamView_DLL.ViewModel.ControlModel;
using Win_DXFConverter_DLL.Model.Converter;
using Win_DXFConverter_DLL.ViewModel;
using Win_EnergyMax_DLL.Model;
using Win_EnergyMax_DLL.ViewModel.ControlModel;
using Win_IOController_DLL.Enum;
using Win_IOController_DLL.Event;
using Win_LaserControl.ViewModel;
using Win_LaserControl_DLL.Core;
using Win_LaserControl_DLL.Model;
using Win_RealSense_DLL.ViewModel;
using Win_RemoteControl_DLL.Model;
using Win_SerialControl_DLL.Enum;
using Win_SerialControl_DLL.Factory;
using Win_SerialControl_DLL.Model;
using Win_SerialControl_DLL.Service;
using Win_SuperBBase_DLL.DeviceTask;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;
using Win_SuperBBase_DLL.ViewModel;
using Win_VisionControl_DLL.Model;
using Win_VisionControl_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    public class MainWindowViewModel : NotifyObjectBase, IDisposable
    {
        public override string ModelName { get; set; } = "MainWindowViewModel";

        public MainWindowViewModel(IMessenger messenger, LogMessageControlModel logMessageControlModel,
                                   IAppConfiguration config, TaskFlowControl flowControl, RecipeManagerService recipeManager,
                                   ISQLiteRepository db = null)
        {
            _Messenger = messenger;
            _Config = config;
            _FlowControl = flowControl;
            _RecipeManager = recipeManager;
            _db = db;

            _PathDat = _Config.DatabasePath;

            _uiDispatcher = Application.Current != null ? Application.Current.Dispatcher : null;

            messenger.Register<VisionTaskCommandMessage>(this, HandleVisionTaskCommandMessage);
            messenger.Register<LightControlTaskCommandMessage>(this, HandleLightControlTaskCommandMessage);
            messenger.Register<RemoteControlTaskCommandMessage>(this, HandleRemoteControlTaskCommandMessage);
            messenger.Register<RealSenseUserControlMessage>(this, HandleRealSenseUserControlMessage);
            messenger.Register<LogMessage>(this, HandleLogMessage);
            messenger.Register<StatusAlertMessage>(this, HandleStatusAlertMessage);
            messenger.Register<EnergyMaxTaskCommandMessage>(this, HandleEnergyMaxTaskCommandMessage);
            messenger.Register<LaserTaskCommandMessage>(this, HandleLaserTaskCommandMessage);
            messenger.Register<ACSTaskCommandMessage>(this, HandleACSTaskCommandMessage);
            messenger.Register<TaskFlowControlMessage>(this, HandleTaskFlowControlMessage);
            messenger.Register<IOControlEventData>(this, HandleIOControlEventMessage);
            messenger.Register<AxisEventData>(this, HandleAxisEventDataMessage);
            messenger.Register<LoginWindowMessage>(this, HandleLoginWindowMessage);
            messenger.Register<BeamViewTaskCommandMessage>(this, HandleBeamViewTaskCommandMessage);
            messenger.Register<RecipeTraceReloadRequestMessage>(this, HandleRecipeTraceReloadRequestMessage);

            _AcsApiAdapt = new AcsApiAdapt();
            _BufferControlService = new BufferControlService(_AcsApiAdapt);
            _MotionControlService = new MotionControlService(_AcsApiAdapt);
            _IOControlService = new IOControlService(_AcsApiAdapt);
            _AcsControllerService = new AcsControllerService(_AcsApiAdapt, _BufferControlService, _MotionControlService, _IOControlService, _Messenger);

            LogMessageControlModel = logMessageControlModel;
            LogMessageControlModel.UpdateMode = LogListUpdateMode.InsertAtTop;

            _Messenger?.Send(new LogMessage(LogSource.SYS, "程式啟動初始化", "初始化MainWindowViewModel", "DONE"));
        }

        #region Constructor / Lifecycle

        public async Task InitializeForLoginAsync()
        {
            if (_Disposed)
                throw new ObjectDisposedException(nameof(MainWindowViewModel));

            if (_IsDatabaseInitialized)
                return;

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                InitializeSQLite(_db, _Config.DatabasePath);

                LoginWindowVM = new LoginWindowViewModel(_Messenger);
                LoginWindowVM.AccountDatas = AccountDatas;

                _IsDatabaseInitialized = true;
            });
        }

        public Task InitializeAsync()
        {
            return InitializeAfterLoginAsync(null);
        }

        public async Task InitializeAfterLoginAsync(IEnumerable<StartupFeatureOption> startupFeatures = null)
        {
            if (_Disposed)
                throw new ObjectDisposedException(nameof(MainWindowViewModel));

            if (_IsInitialized)
                return;

            _FlowControlAbort = false;
            _FlowControlRunningAbort = false;

            _IsInitializingRecipe = true;
            _InitializationRecipeCompleted = false;
            _InitializationRecipeFailed = false;
            _InitializationAbortReason = string.Empty;

            RegisterFlowControlProgressEvents();

            try
            {
                UpdateStartupProgress("FlowControl", "啟動 FlowControl 排程器", 0);

                //await StartFlowControlAsync().ConfigureAwait(false);
                await StartFlowControlAsync();

                var dispatcher = _uiDispatcher;
                if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
                    return;

                await dispatcher.InvokeAsync(() =>
                {
                    if (_Disposed)
                        return;

                    UpdateStartupProgress("Modules", "初始化硬體與子模組", 5);

                    if (!_IsDatabaseInitialized)
                    {
                        InitializeSQLite(_db, _Config.DatabasePath);
                        _IsDatabaseInitialized = true;
                    }

                    InitializeCommands();
                    InitializeDXFControls(); // 初始化 DXF 控制模組，因為 DXFVM 需要在 RecipeEditorVM 之前初始化

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureIOCard))
                    {
                        UpdateStartupProgress(FeatureIOCard, "初始化 IO 控制模組", 6);
                        InitializeIOControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureIOCard, "略過 IO 控制模組", 6);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureIOCard, "Skipped"));
                    }

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureMotionData))
                    {
                        UpdateStartupProgress(FeatureMotionData, "初始化 Motion / ACS 控制模組", 8);
                        InitializeMotionControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureMotionData, "略過 Motion / ACS 控制模組", 8);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureMotionData, "Skipped"));
                    }

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureVision))
                    {
                        UpdateStartupProgress(FeatureVision, "初始化 Vision 控制模組", 10);
                        InitializeVisionControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureVision, "略過 Vision 控制模組", 10);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureVision, "Skipped"));
                    }

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureSerialControl))
                    {
                        UpdateStartupProgress(FeatureSerialControl, "初始化 Serial 控制模組", 12);
                        InitializeSerialControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureSerialControl, "略過 Serial 控制模組", 12);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureSerialControl, "Skipped"));
                    }

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureRemoteControl))
                    {
                        UpdateStartupProgress(FeatureRemoteControl, "初始化 RemoteControl / SuperbCON", 14);
                        InitializeRemoteControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureRemoteControl, "略過 RemoteControl / SuperbCON", 14);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureRemoteControl, "Skipped"));
                    }

                    /* DXF 控制模組初始化已提前到 RecipeEditorVM 初始化之前，因為 RecipeEditorVM 需要使用 DXFVM 2026/12/05 Thomas
                    if (IsStartupFeatureEnabled(startupFeatures, FeatureDXF))
                    {
                        UpdateStartupProgress(FeatureDXF, "初始化 DXF 控制模組", 16);
                        InitializeDXFControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureDXF, "略過 DXF 控制模組", 16);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureDXF, "Skipped"));
                    }
                    /* DXF 控制模組初始化已提前到 RecipeEditorVM 初始化之前，因為 RecipeEditorVM 需要使用 DXFVM 2026/12/05 Thomas*/

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureLaserControl))
                    {
                        UpdateStartupProgress(FeatureLaserControl, "初始化 Laser", 18);
                        InitializeLaserControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureLaserControl, "略過 Laser", 18);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureLaserControl, "Skipped"));
                    }

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureBeamView))
                    {
                        UpdateStartupProgress(FeatureBeamView, "初始化 BeamView", 20);
                        InitializeBeamViewControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureBeamView, "略過 BeamView", 20);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureBeamView, "Skipped"));
                    }

                    if (IsStartupFeatureEnabled(startupFeatures, FeatureEnergyMax))
                    {
                        UpdateStartupProgress(FeatureEnergyMax, "初始化 EnergyMax", 22);
                        InitializeEnergyMaxControls();
                    }
                    else
                    {
                        UpdateStartupProgress(FeatureEnergyMax, "略過 EnergyMax", 22);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "StartupFeature", FeatureEnergyMax, "Skipped"));
                    }

                    RecipeManagePageVM = new RecipeManagePageModel(_Messenger, LaserSettingDatas);
                    RecipeManagePageVM.PropertyChanged += RecipeManagePageVM_PropertyChanged;
                    RecipeManagePageVM.LCM = _LaserControlModule?.ControlVM;

                    RecipeTraceListModel = new RecipeTraceListModel(_Messenger);

                    if (LoginWindowVM == null)
                    {
                        LoginWindowVM = new LoginWindowViewModel(_Messenger);
                        LoginWindowVM.AccountDatas = AccountDatas;
                    }

                    StatusAlertWindowVM = new StatusAlertWindowViewModel(_Messenger)
                    {
                        ButtonType = 1
                    };

                    ErrorCodeAlertWindowVM = new ErrorCodeAlertWindowViewModel(_Messenger)
                    {
                        ButtonType = 1
                    };

                    var ctx = new RecipeRuntimeContext
                    {
                        Acs = _AcsControllerService,
                        IOControl = _IOControlModule?.IOService?.IOAdapt,
                        LaserProvider = () => CurrentLaser,
                        EnergyMaxProvider = () => _EnergyMaxModule?.ControlVM?.EnergyMaxAdapter,
                        BeamView = BeamViewControlVM?.BeamViewAdapter,
                        AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0,
                        AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1,
                        IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort
                    };

                    RecipeEditorVM = new RecipeEditorViewModel(_Messenger, ctx);

                    ClockControlModel = new ClockControlModel();
                    ClockControlModel.Initial();

                    InitializeUiCollectionsAndCharts();
                    InitializeTimers();
                });

                UpdateStartupProgress("Initialize.xaml", "加入初始化 Recipe", 24);

                bool initOk = await RunInitializeRecipeAsync().ConfigureAwait(false);
                if (!initOk)
                {
                    _InitializationRecipeFailed = true;
                    UpdateStartupProgress("Failed", _InitializationAbortReason, TaskProgress);
                    return;
                }

                _IsInitialized = true;

                UpdateStartupProgress("Completed", "初始化完成", 100);
            }
            catch (Exception ex)
            {
                _InitializationRecipeFailed = true;
                _InitializationAbortReason = ex.Message;

                UpdateStartupProgress("Exception", ex.Message, TaskProgress);

                _Messenger?.Send(new LogMessage(
                    LogSource.SYS,
                    "InitializeAfterLoginAsync",
                    "Exception",
                    ex.Message));
            }
            finally
            {
                _IsInitializingRecipe = false;
            }
        }

        public new void Dispose()
        {
            if (_Disposed)
                return;

            _Disposed = true;
            _Messenger?.Send(new LogMessage(LogSource.SYS, "程式關閉", "程式關閉", "Dispose"));

            #region Unsubscribe events and dispose modules

            if (_IOControlModule != null)
            {
                _IOControlModule.StatusChanged -= OnIOControlStatusChanged;
            }
            if (RecipeManagePageVM != null)
            {
                RecipeManagePageVM.PropertyChanged -= RecipeManagePageVM_PropertyChanged;
            }
            if (VisionControlVM != null)
            {
                VisionControlVM.PropertyChanged -= VisionControlVM_PropertyChanged;
            }
            if (RealSenseControlVM != null)
            {
                RealSenseControlVM.PropertyChanged -= RealSenseControlVM_PropertyChanged;
            }
            if (DXFVM != null)
            {
                DXFVM.PropertyChanged -= DXFVM_PropertyChanged;
            }

            #endregion

            #region Stop timers

            if (_RemoteControlPollingTimer != null)
            {
                _RemoteControlPollingTimer.Stop();
                _RemoteControlPollingTimer = null;
            }

            if (_busySyncTimer != null)
            {
                _busySyncTimer.Stop();
                _busySyncTimer = null;
            }

            if (_serialPollingTimer != null)
            {
                _serialPollingTimer.Stop();
                _serialPollingTimer = null;
            }

            if (_CheckMachineStatusTimer != null)
            {
                _CheckMachineStatusTimer.Stop();
                _CheckMachineStatusTimer = null;
            }

            if (_LaserControlPollingTimer != null)
            {
                _LaserControlPollingTimer.Stop();
                _LaserControlPollingTimer = null;
            }

            if (_taskTimer != null)
            {
                _taskTimer.Stop();
                _taskTimer = null;
            }

            #endregion

            #region Stop flow control

            UnregisterFlowControlProgressEvents();

            if (_flowControlCts != null)
            {
                _flowControlCts.Cancel();
                _flowControlCts.Dispose();
                _flowControlCts = null;
            }

            _FlowControl?.Stop();

            #endregion

            #region Release UI-related resources

            if (_ErrorCodeAlertWindowSingleton != null)
            {
                try
                {
                    _ErrorCodeAlertWindowSingleton.Close();
                }
                catch
                {
                }
                finally
                {
                    _ErrorCodeAlertWindowSingleton = null;
                }
            }

            #endregion

            #region Disconnect and dispose modules

            ClockControlModel?.Dispose();

            if (_SerialControl != null)
            {
                try
                {
                    if (_SerialControl.IsOpen)
                    {
                        Task.Run(() => _SerialControl.DisconnectAsync()).Wait(2000);
                    }
                }
                catch
                {
                }
                finally
                {
                    _SerialControl.Dispose();
                    _SerialControl = null;
                }
            }

            if (_RCMModel != null)
            {
                try
                {
                    _RCMModel.Disconnect();
                }
                catch
                {
                }
                finally
                {
                    _RCMModel.Dispose();
                    _RCMModel = null;
                }
            }

            if (OPTLightControlModel != null && OPTLightControlModel.IsConnected)
            {
                OPTLightControlModel.Disconnect();
            }

            if (VisionControlVM != null)
            {
                try
                {
                    if (VisionControlVM.IsConnected)
                        VisionControlVM.Disconnect();
                }
                catch
                {
                }
                finally
                {
                    VisionControlVM.Dispose();
                    VisionControlVM = null;
                }
            }

            if (RealSenseControlVM != null)
            {
                try
                {
                    if (RealSenseControlVM.IsConnected)
                        RealSenseControlVM.Disconnect();
                }
                catch
                {
                }
                finally
                {
                    RealSenseControlVM.Dispose();
                    RealSenseControlVM = null;
                }
            }

            if (RecipeEditorVM != null)
            {
                RecipeEditorVM.Dispose();
                RecipeEditorVM = null;
            }

            _LaserControlModule?.Dispose();
            _LaserControlModule = null;

            _EnergyMaxModule?.Dispose();
            _EnergyMaxModule = null;

            if (_IOControlModule != null)
            {
                _IOControlModule.Dispose();
                _IOControlModule = null;
            }

            _AcsControllerService?.Dispose();

            #endregion

            _Messenger?.UnregisterAll(this);

            base.Dispose();
        }

        #endregion

        #region Startup / Initialization Progress

        private const string FeatureIOCard = "IOCard.ini";
        private const string FeatureMotionData = "MotionData.ini";
        private const string FeatureVision = "Vision.ini";
        private const string FeatureEnergyMax = "EnergyMax.ini";
        private const string FeatureBeamView = "BeamView.ini";
        private const string FeatureRemoteControl = "RemoteControl.ini";
        private const string FeatureDXF = "DXF.ini";
        private const string FeatureLaserControl = "LaserControl.ini";
        private const string FeatureSerialControl = "PowerMeter.ini";

        private static readonly string[] StartupMainIniNames = new[]
        {
            "BeamView.ini",
            "EnergyMax.ini",
            "Vision.ini",
            "IOCard.ini",
            "MotionData.ini",
            "LaserControl.ini",
            "RemoteControl.ini",
            "DXF.ini"
        };

        private bool IsStartupFeatureEnabled(IEnumerable<StartupFeatureOption> startupFeatures, string iniName)
        {
            if (startupFeatures == null)
                return true;

            string targetName = Path.GetFileName(iniName);
            string targetNameWithoutExtension = Path.GetFileNameWithoutExtension(iniName);

            var feature = startupFeatures.FirstOrDefault(x =>
                string.Equals(Path.GetFileName(x.Name), targetName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetFileNameWithoutExtension(x.Name), targetNameWithoutExtension, StringComparison.OrdinalIgnoreCase));

            if (feature == null)
                return false;

            return feature.IsAvailable && feature.IsEnabled;
        }

        private bool _IsStartupOptionEditable = true;
        public bool IsStartupOptionEditable
        {
            get => _IsStartupOptionEditable;
            set => SetProperty(ref _IsStartupOptionEditable, value);
        }

        private bool _IsStartupOptionSaveEnabled = false;
        public bool IsStartupOptionSaveEnabled
        {
            get => _IsStartupOptionSaveEnabled;
            set => SetProperty(ref _IsStartupOptionSaveEnabled, value);
        }

        private bool _IsStartupSelectionFileRequired = false;
        public bool IsStartupSelectionFileRequired
        {
            get => _IsStartupSelectionFileRequired;
            set => SetProperty(ref _IsStartupSelectionFileRequired, value);
        }

        public string StartupFeatureSelectionPath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "StartupFeatureSelection.ini");

        public bool HasStartupFeatureSelectionFile()
        {
            return File.Exists(StartupFeatureSelectionPath);
        }

        private string _StartupFlowStepName = string.Empty;
        public string StartupFlowStepName
        {
            get => _StartupFlowStepName;
            set => SetProperty(ref _StartupFlowStepName, value);
        }

        private string _StartupFlowStepDescription = string.Empty;
        public string StartupFlowStepDescription
        {
            get => _StartupFlowStepDescription;
            set => SetProperty(ref _StartupFlowStepDescription, value);
        }

        private string _StartupProgressMessage = string.Empty;
        public string StartupProgressMessage
        {
            get => _StartupProgressMessage;
            set => SetProperty(ref _StartupProgressMessage, value);
        }

        private void UpdateStartupProgress(string stepName, string description, double progress)
        {
            var dispatcher = _uiDispatcher;

            void Update()
            {
                StartupFlowStepName = stepName;
                StartupFlowStepDescription = description;
                StartupProgressMessage = $"{stepName} - {description}";
                TaskProgress = progress;
            }

            if (dispatcher == null || dispatcher.CheckAccess())
                Update();
            else
                dispatcher.BeginInvoke(new Action(Update));
        }

        private bool _IsFlowControlProgressRegistered = false;

        private void RegisterFlowControlProgressEvents()
        {
            if (_FlowControl == null || _IsFlowControlProgressRegistered)
                return;

            _FlowControl.TaskStarted += OnFlowControlTaskStarted;
            _FlowControl.TaskCompleted += OnFlowControlTaskCompleted;
            _FlowControl.TaskFailed += OnFlowControlTaskFailed;

            _IsFlowControlProgressRegistered = true;
        }

        private void UnregisterFlowControlProgressEvents()
        {
            if (_FlowControl == null || !_IsFlowControlProgressRegistered)
                return;

            _FlowControl.TaskStarted -= OnFlowControlTaskStarted;
            _FlowControl.TaskCompleted -= OnFlowControlTaskCompleted;
            _FlowControl.TaskFailed -= OnFlowControlTaskFailed;

            _IsFlowControlProgressRegistered = false;
        }

        private ObservableCollection<StartupFeatureOption> _StartupFeatureOptions = new ObservableCollection<StartupFeatureOption>();
        public ObservableCollection<StartupFeatureOption> StartupFeatureOptions
        {
            get => _StartupFeatureOptions;
            set => SetProperty(ref _StartupFeatureOptions, value);
        }

        private ObservableCollection<StartupFeatureOption> _StartupMainFeatureOptions = new ObservableCollection<StartupFeatureOption>();
        public ObservableCollection<StartupFeatureOption> StartupMainFeatureOptions
        {
            get => _StartupMainFeatureOptions;
            set => SetProperty(ref _StartupMainFeatureOptions, value);
        }

        private ObservableCollection<StartupFeatureOption> _StartupPlusInFeatureOptions = new ObservableCollection<StartupFeatureOption>();
        public ObservableCollection<StartupFeatureOption> StartupPlusInFeatureOptions
        {
            get => _StartupPlusInFeatureOptions;
            set => SetProperty(ref _StartupPlusInFeatureOptions, value);
        }

        public void LoadStartupFeatureOptions()
        {
            StartupFeatureOptions.Clear();
            StartupMainFeatureOptions.Clear();
            StartupPlusInFeatureOptions.Clear();

            string filesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files");

            var existingIniFiles = Directory.Exists(filesDir)
                ? Directory.GetFiles(filesDir, "*.ini")
                : Array.Empty<string>();

            var existingIniMap = existingIniFiles
                .GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var iniName in StartupMainIniNames)
            {
                bool exists = existingIniMap.TryGetValue(iniName, out string filePath);

                var option = new StartupFeatureOption
                {
                    Name = iniName,
                    FilePath = exists ? filePath : Path.Combine(filesDir, iniName),
                    GroupName = "MainList",
                    IsAvailable = exists,
                    IsEnabled = exists
                };

                StartupMainFeatureOptions.Add(option);
                StartupFeatureOptions.Add(option);
            }

            foreach (var file in existingIniFiles)
            {
                string fileName = Path.GetFileName(file);

                bool isMainIni = StartupMainIniNames.Any(x =>
                    string.Equals(x, fileName, StringComparison.OrdinalIgnoreCase));

                if (isMainIni)
                    continue;

                var option = new StartupFeatureOption
                {
                    Name = fileName,
                    FilePath = file,
                    GroupName = "PlusInList",
                    IsAvailable = true,
                    IsEnabled = false
                };

                StartupPlusInFeatureOptions.Add(option);
                StartupFeatureOptions.Add(option);
            }
        }

        public void LoadStartupFeatureOptions(bool applySavedSelection = false)
        {
            StartupFeatureOptions.Clear();
            StartupMainFeatureOptions.Clear();
            StartupPlusInFeatureOptions.Clear();

            string filesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files");

            var existingIniFiles = Directory.Exists(filesDir)
                ? Directory.GetFiles(filesDir, "*.ini")
                : Array.Empty<string>();

            var existingIniMap = existingIniFiles
                .GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var iniName in StartupMainIniNames)
            {
                bool exists = existingIniMap.TryGetValue(iniName, out string filePath);

                var option = new StartupFeatureOption
                {
                    Name = iniName,
                    FilePath = exists ? filePath : Path.Combine(filesDir, iniName),
                    GroupName = "MainList",
                    IsAvailable = exists,
                    IsEnabled = exists
                };

                StartupMainFeatureOptions.Add(option);
                StartupFeatureOptions.Add(option);
            }

            foreach (var file in existingIniFiles)
            {
                string fileName = Path.GetFileName(file);

                bool isMainIni = StartupMainIniNames.Any(x =>
                    string.Equals(x, fileName, StringComparison.OrdinalIgnoreCase));

                if (isMainIni)
                    continue;

                var option = new StartupFeatureOption
                {
                    Name = fileName,
                    FilePath = file,
                    GroupName = "PlusInList",
                    IsAvailable = true,
                    IsEnabled = false
                };

                StartupPlusInFeatureOptions.Add(option);
                StartupFeatureOptions.Add(option);
            }

            if (applySavedSelection)
                ApplySavedStartupFeatureOptions();
        }

        public void SaveStartupFeatureOptions()
        {
            if (!IsStartupOptionSaveEnabled)
                return;

            string dir = Path.GetDirectoryName(StartupFeatureSelectionPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var lines = new List<string>
            {
                "[StartupFeatures]"
            };

            foreach (var option in StartupFeatureOptions)
            {
                string name = Path.GetFileName(option.Name);
                bool enabled = option.IsAvailable && option.IsEnabled;
                lines.Add($"{name}={(enabled ? "1" : "0")}");
            }

            File.WriteAllLines(StartupFeatureSelectionPath, lines, Encoding.UTF8);

            _Messenger?.Send(new LogMessage(
                LogSource.SYS,
                "StartupFeature",
                "Save",
                StartupFeatureSelectionPath));
        }

        private void ApplySavedStartupFeatureOptions()
        {
            if (!File.Exists(StartupFeatureSelectionPath))
                return;

            var savedMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            foreach (var rawLine in File.ReadAllLines(StartupFeatureSelectionPath, Encoding.UTF8))
            {
                string line = rawLine?.Trim();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                    continue;

                int equalIndex = line.IndexOf('=');
                if (equalIndex <= 0)
                    continue;

                string key = line.Substring(0, equalIndex).Trim();
                string value = line.Substring(equalIndex + 1).Trim();

                savedMap[key] = value == "1" ||
                                value.Equals("true", StringComparison.OrdinalIgnoreCase);
            }

            foreach (var option in StartupFeatureOptions)
            {
                string name = Path.GetFileName(option.Name);

                if (!option.IsAvailable)
                {
                    option.IsEnabled = false;
                    continue;
                }

                if (savedMap.TryGetValue(name, out bool enabled))
                    option.IsEnabled = enabled && option.IsAvailable;
            }
        }

        public string StartupOptionWindowTitle
        {
            get
            {
                switch (UserMode)
                {
                    case 0:
                        return "Admin 啟動選項";
                    case 1:
                        return "Engineer 啟動選項";
                    default:
                        return "Operator 啟動項目確認";
                }
            }
        }

        public string StartupOptionDescription
        {
            get
            {
                switch (UserMode)
                {
                    case 0:
                        return "可調整本次啟動項目，按下啟動後會儲存為預設啟動設定。MainList 為主要啟動 ini；檔案存在則預設啟用，不存在則不可勾選。PlusInList 為其餘 ini，預設不啟用。";

                    case 1:
                        return "可調整本次啟動項目，但不會儲存為預設設定。需先由 Admin 建立 StartupFeatureSelection.ini。";

                    default:
                        return "依 Admin 儲存的預設啟動設定啟動。Operator 模式不可修改啟動項目，僅可確認後啟動。";
                }
            }
        }

        #endregion

        #region Module Initialization

        private void InitializeSQLite(ISQLiteRepository db, string databasePath)
        {
            if (db == null)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "資料庫未設定", _PathDat, "ISQLiteRepository 未注入"));
                return;
            }
            if (!File.Exists(_PathDat))
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "資料庫檔案不存在", _PathDat, "請確認資料庫檔案是否存在"));
                return;
            }
            _DataBaseModule = new DataBaseModule(db, databasePath);
            if (_DataBaseModule.IsDatabaseReady())
            {
                _DataBaseModule.LoadAllData(this);
                //UserMode = 2; // 由 LoginWindow 啟動時決定
                SelectedLaserSettingItem = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532"))
                    ?? (LaserSettingDatas.Count > 0 ? LaserSettingDatas[0] : null);
                SelectedPWMeasurement = PWMeasurementDatas.FirstOrDefault(x => x.Name.Contains("532"))
                    ?? (PWMeasurementDatas.Count > 0 ? PWMeasurementDatas[0] : null);
            }
        }

        private void InitializeCommands()
        {
            ZoomInCommand = new RelayCommand(_ => DXFVM.ZoomAtCenter(1.1));
            ZoomOutCommand = new RelayCommand(_ => DXFVM.ZoomAtCenter(1 / 1.1));
            LoadCommand = new RelayCommand(_ =>
            {
                DXFVM.LoadDxfFile();
                Model.RecipeTrace.Write("LOAD_DXF", $"File={DXFVM.PathDXFFile}");
            });
            LoadDXFFileCommand = new RelayCommand(_ => LoadDXFFile());
            SaveCommand = new RelayCommand(_ => DXFVM.SaveDxfFile());
            ResetViewCommand = new RelayCommand(_ => DXFVM.ResetView());
            SpotLightCommand = new RelayCommand(_ => { DXFVM.IsUseSpotLight = true; DXFVM.SpotLightPosX = MotionDashboardViewModel.StagePosXValue; DXFVM.SpotLightPosY = MotionDashboardViewModel.StagePosYValue; });
            IntersectionCommand = new RelayCommand(_ => { DXFVM.CreateIntersectionGeometries(0, 1); });
            SetACSAxesCommand = new RelayCommand(_ => DXFVM.ACSPL_LCI_SetParameters(
                0, 100, 10000, 5000,
                1, 100, 10000, 5000));
            GetACSPL_LCICommand = new RelayCommand(_ => MessageBox.Show(TempText = DXFVM.ACSPL_LCI_GetCodeString(ACSPL_Converter.Enum_ACSPL_Converter_Mode.PULSE, 0.002f, 5), "ACSPL_LCI"));
            SelectPageTypeCommand = new RelayCommand(_ =>
            {
                if (_ is PageEnum page)
                {
                    SelectPageType(page);
                }
            });
            SelectEngPageTypeCommand = new RelayCommand(_ =>
            {
                if (_ is EngSubPageEnum page)
                {
                    SelectEngPageType(page);
                }
            });
            AlertTowerTestCommand = new RelayCommand(_ =>
            {
                Task.Run(() =>
                {
                    // 測試 Alert Tower 狀態變化
                    var states = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
                    foreach (var state in states)
                    {
                        AlertTowerUserControlModel.StateCode = state;
                        Thread.Sleep(1000); // 暫停半秒以觀察變化
                    }
                });
            });
            VisionLiveCommand = new RelayCommand(_ => VisionControlVM.StartAcquisition());
            VisionGrabCommand = new RelayCommand(_ =>
            {
                if (VisionControlVM.IsAcquiring)
                {
                    VisionControlVM.StopAcquisition();
                }
                VisionControlVM.Grab();
            }
            );
            VisionStopCommand = new RelayCommand(_ => VisionControlVM.StopAcquisition());
            VisionZoomCommand = new RelayCommand(_ =>
            {
                if (_ is string direction)
                {
                    VisionControlVM.ZoomExecute(direction);
                    if (direction == "In")
                        VisionZoom *= 1.1;
                    else if (direction == "Out")
                        VisionZoom /= 1.1;
                    else if (direction == "Fit")
                        VisionZoom = 1;
                    VisionZoom = VisionControlVM.Zoom;
                }
            });
            VisionSaveCommand = new RelayCommand(_ =>
            {
                VisionControlVM.SaveImage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"Image-{DateTime.Now.ToString("yyyy-MM-dd hhmmss")}.png"));
            });

            LightControlCommand = new RelayCommand(_ =>
            {
                if (_ is string cmd)
                {
                    if (cmd == "Default")
                    {
                        if (!IsLightControlConnected)
                        {
                            OPTLightControlModel.Connect(LighControlIPAddress);
                            OnPropertyChanged(nameof(IsLightControlConnected));
                        }
                        if (IsLightControlConnected)
                        {
                            LighControlValue_0 = _LighControlValueDefault[0];
                            LighControlValue_1 = _LighControlValueDefault[1];
                            LighControlValue_2 = _LighControlValueDefault[2];
                            LighControlValue_3 = _LighControlValueDefault[3];
                        }
                    }
                }
            });

            DXF_Settings_SetToChuckCommand = new RelayCommand(_ =>
            {
                if (null != SelectedDXFControl && RecipeManagerList.Count > SelectedDXFControl.Index)
                {
                    SelectedDXFControl.PositionX = RecipeManagerList[SelectedDXFControl.Index].ChuckOffsetX + AddtoChuckOffsetX - (SelectedDXFControl.DxfCanvasCenterX - SelectedDXFControl.DxfBoundsLeft);
                    SelectedDXFControl.PositionY = RecipeManagerList[SelectedDXFControl.Index].ChuckOffsetY + AddtoChuckOffsetY - (SelectedDXFControl.DxfCanvasCenterY - SelectedDXFControl.DxfBoundsTop);
                    RecipeManagerList[SelectedDXFControl.Index].ChuckOffsetX += AddtoChuckOffsetX;
                    RecipeManagerList[SelectedDXFControl.Index].ChuckOffsetY += AddtoChuckOffsetY;
                    LastAddtoChuckOffsetX = AddtoChuckOffsetX;
                    LastAddtoChuckOffsetY = AddtoChuckOffsetY;
                    Debug.WriteLine($"DxfCanvasCenter ({SelectedDXFControl.DxfCanvasCenterX}, {SelectedDXFControl.DxfCanvasCenterY})");
                    Debug.WriteLine($"ViewCenter ({SelectedDXFControl.ViewActualWidth}, {SelectedDXFControl.ViewActualHeight})");
                }
            });

            DXF_Settings_AddToChuckCommand = new RelayCommand(_ =>
            {
                if (RecipeManagerList.Count >= DXF_Count_Max)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "RCM", "DXF", $"發生超過最大DXF數量({DXF_Count_Max})的警告，忽略"));
                    return;
                }

                var tempRecipeManager = new RecipeManager()
                {
                    Index = RecipeManagerList.Count,
                    ChuckOffsetX = AddtoChuckOffsetX,
                    ChuckOffsetY = AddtoChuckOffsetY,
                    LaserControl = (LaserControlType)SelectedLaserControlIndex,
                    LaserSettingName = SelectedLaserSettingItem,
                    RecipeName = SelectedRecipeItem,
                    RecipeDxfPathInfos = _DXFSegmentsListItems
                };

                LastAddtoChuckOffsetX = 0;// AddtoChuckOffsetX;
                LastAddtoChuckOffsetY = 0;// AddtoChuckOffsetY;
                RecipeManagerList.Add(tempRecipeManager);
                OnDxfCanvasesUpdated?.Invoke("Add");
            });

            Segment_Settings_SetCommand = new RelayCommand(_ =>
            {
                if (_ is string cmd)
                {
                    if (cmd == "Recipe")
                    {
                        if (null != SelectedDXFControl)
                        {
                            if (RecipeManagerList.Count > 0)
                            {
                                var cellRecipe = RecipeManagerList[SelectedDXFControl.Index];
                                cellRecipe.RecipeName = SelectedRecipeItem;
                                Model.RecipeTrace.Write("SET_RCP", $"File={SelectedRecipeItem}; Cell=#{cellRecipe.Index}");
                                foreach (var cell in cellRecipe.RecipeDxfPathInfos)
                                {
                                    cell.RecipeParameter = SelectedRecipeItem;
                                }
                                return;
                            }
                        }
                        else
                        {
                            foreach (var cell in DXFSegmentsListItems)
                            {
                                cell.RecipeParameter = SelectedRecipeItem;
                            }
                        }
                    }
                    else if (cmd == "LaserControl")
                    {
                        if (null != SelectedDXFControl)
                        {
                            if (RecipeManagerList.Count > 0)
                            {
                                var cellRecipe = RecipeManagerList[SelectedDXFControl.Index];
                                foreach (var cell in cellRecipe.RecipeDxfPathInfos)
                                {
                                    cell.ControlParameter = SelectedLaserControlItem;
                                }
                            }
                        }
                        else
                        {
                            foreach (var cell in DXFSegmentsListItems)
                            {
                                cell.ControlParameter = SelectedLaserControlItem;
                            }
                        }
                    }
                    else if (cmd == "LaserSetting")
                    {
                        if (null != SelectedDXFControl)
                        {
                            if (RecipeManagerList.Count > 0)
                            {
                                var cellRecipe = RecipeManagerList[SelectedDXFControl.Index];
                                foreach (var cell in cellRecipe.RecipeDxfPathInfos)
                                {
                                    cell.LaserParameter = SelectedLaserSettingItem.Name;
                                }
                            }
                        }
                        else
                        {
                            foreach (var cell in DXFSegmentsListItems)
                            {
                                cell.LaserParameter = SelectedLaserSettingItem.Name;
                            }
                        }
                    }
                }
            });

            SaveDefaultCommand = new RelayCommand(_ =>
            {

            });

            RemoteControlCommand = new RelayCommand(_ =>
            {
                if (_ is string cmd)
                {
                    string errorMsg = string.Empty;
                    if (cmd == "PowerMeter")
                    {
                        if (SpPageEnabled_SuperbCON)
                        {
                            _RCMModel.RecipeUnload(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes\\PowerMeter.rcp"), ref errorMsg);
                            _RCMModel.RecipeLoad(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes\\PowerMeter.rcp"), ref errorMsg);

                            _RCMModel.SetVar("repetition_startkHz", SelectedPWMeasurement.StartPW.ToString(), ref errorMsg);
                            _RCMModel.SetVar("interval", SelectedPWMeasurement.IncrementalPW.ToString(), ref errorMsg);
                            _RCMModel.SetVar("loopCount", $"{(SelectedPWMeasurement.EndPW - SelectedPWMeasurement.StartPW) / SelectedPWMeasurement.IncrementalPW}", ref errorMsg);
                            _RCMModel.SetVar("CoolingTime", SelectedPWMeasurement.CoolingTime.ToString(), ref errorMsg);
                            _RCMModel.SetVar("EmittedTime", SelectedPWMeasurement.EmittedTime.ToString(), ref errorMsg);
                            _RCMModel.SetVar("MeasurementTime", SelectedPWMeasurement.MeasurementTime.ToString(), ref errorMsg);
                            if (!string.IsNullOrEmpty(errorMsg))
                            {
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "RCM", "PowerMeter", $"發生參數不存在的警告，忽略:{errorMsg}"));
                            }
                            if (!_RCMModel.IsConnectedToHardware)
                                _RCMModel.ConnectedToHardware(ref errorMsg);
                            if (!string.IsNullOrEmpty(errorMsg))
                            {
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "RCM", "ConnectedToHardware", $"Exception:{errorMsg}"));
                                return;
                            }

                            _FlowControl.AddTask(new RemoteControlRecipeTask(_RCMModel, RemoteControlRecipeTaskAction.Compile));
                            Debug.WriteLine($"_RCMModel.Estimate():{_RCMModel.Estimate()}");
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "RCM", "PowerMeter", $"預估時間:{_RCMModel.Estimate()}"));
                            if (_RCMModel.IsConnectedToHardware)
                                _FlowControl.AddTask(new RemoteControlRecipeTask(_RCMModel, RemoteControlRecipeTaskAction.Run));
                        }
                    }
                }
            });

            FlowControlStopCommand = new RelayCommand(_ =>
            {
                Model.RecipeTrace.Write("STOP", "使用者按下 STOP，佇列已清空");
                if (!_FlowControlRunningAbort) _FlowControlRunningAbort = true;
                _FlowControlAbort = true;
                if (_AcsControllerService.IsConnected)
                {
                    _AcsControllerService.HaltAllSystemAxes();
                }
                _FlowControl.Stop();
                AddLaserShutdownTask(SelectedLaserSettingItem?.WaveLength ?? "532nm", 1000, "STOP, Laser Off");
                Task.Run(async () =>
                {
                    await Task.Delay(1000).ConfigureAwait(false);
                    if (_Disposed)
                        return;
                    await _FlowControl.StartAsync(FlowControlToken).ConfigureAwait(false);
                    if (!_Disposed)
                    {
                        _FlowControlAbort = false;
                    }
                });
            });

            FlowControlContinueCommand = new RelayCommand(_ =>
            {
                _Messenger?.Send(new LogMessage(LogSource.UI, "連續流程", "Start", "進行自動流程訊號連續模式"));

                #region Set Parameters

                _FlowControlAbort = false;
                _FlowControlRunningAbort = false;
                StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                StatusAlertWindowVM.ButtonType = 1;
                if (EnabledRecipeManagers.Count <= 0)
                {
                    StatusAlertWindowVM.ButtonType = 0;
                    StatusAlertWindowVM.AlertMessage = RecipeManagerList.Count > 0 ? "所有加工行均已停用，請至少啟用一行" : $"製程未選取，請選擇製程";
                    var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                    alertWindow.Owner = Application.Current.MainWindow; ;
                    alertWindow.ShowDialog();
                    return;
                }
                FlowControlHistory.Clear();

                var laserService = CurrentLaser;
                var laserSetting = SelectedLaserSettingItem?.Clone();
                var delayValue = RecipeManagePageVM.RP_Delay_Value;
                var isUseLaser = RecipeManagePageVM.IsUseLaser;
                int burstCount = laserSetting.LaserBurstCount;
                var laserDelayAfterTrigger = 1.0 * 1000 / laserSetting.LaserRepetitionRate;
                _Messenger?.Send(new LogMessage(LogSource.SYS, "連續流程", $"Parameter", $"Burst單發間隔 : {laserDelayAfterTrigger}"));
                var laserDelayAfterTriggerBurstCount = (burstCount) * 1000 / laserSetting.LaserRepetitionRate + 50;
                if (burstCount > 1)
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "連續流程", "Parameter", $"Burst {burstCount} 發間隔: {laserDelayAfterTriggerBurstCount}"));
                var isUseMotion = true;
                var isUseBeamView = false;
                var isUseEnergyMax = false;
                var motionPositionsSnapshot = MotionPositionsDatas.Select(x => x.Clone()).ToList();
                var motion_T1_Position_P1 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P1")?.Position_t1 ?? 0.0;
                var motion_T1_Position_P0 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P0")?.Position_t1 ?? 0.0;
                var motion_XY_LaserOffset = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
                var currentVelX = MotionDashboardViewModel.AxisDatas.FirstOrDefault(x => x.AxisNo == AxisX).Velocity;
                var currentVelY = MotionDashboardViewModel.AxisDatas.FirstOrDefault(x => x.AxisNo == AxisY).Velocity;
                double velX = Math.Abs(RecipeManagePageVM.RP_PitchX_Value) / laserDelayAfterTriggerBurstCount * 1000;
                double velY = Math.Abs(RecipeManagePageVM.RP_PitchY_Value) / laserDelayAfterTriggerBurstCount * 1000;

                #endregion

                #region Check Device Status

                _Messenger?.Send(new LogMessage(LogSource.SYS, "連續流程", "Device", "確認設備連線狀態"));
                if (!CheckDeviceConnections(isUseMotion, isUseLaser, isUseBeamView, isUseEnergyMax, out string errorMsg))
                {
                    StatusAlertWindowVM.AlertMessage = $"{errorMsg}，請確認設備狀態或按下OK繼續";
                    var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                    alertWindow.Owner = Application.Current.MainWindow; ;
                    alertWindow.ShowDialog();
                    if (!StatusAlertWindowVM.IsOKPressed)
                    {
                        return;
                    }
                }
                MotionDashboardViewModel.SetAxisDataAsDefault();
                MotionDashboardViewModel.AxesEnabledCommand.Execute(null);
                DXFVM.IsUseSpotLight = true;

                #endregion

                Func<Recipes.PathSource, IList<Recipes.XY>> pathProvider = (src) =>
                {
                    var pts = new List<Recipes.XY>();
                    if (src == Recipes.PathSource.RecipeManagerList)
                    {
                        foreach (var cell in EnabledRecipeManagers)
                        {
                            int idx = 0;
                            foreach (var seg in cell.RecipeDxfPathInfos)
                                foreach (var v in seg.Vertices)
                                {
                                    double x = v.X + (motion_XY_LaserOffset != null ? motion_XY_LaserOffset.Position_x : 0);
                                    double y = v.Y + (motion_XY_LaserOffset != null ? motion_XY_LaserOffset.Position_y : 0);

                                    double? attn = null;
                                    if (cell.Attenuators != null && idx < cell.Attenuators.Count)
                                        attn = cell.Attenuators[idx];

                                    int? burstLength = null;
                                    if (cell.BurstCounts != null && idx < cell.BurstCounts.Count)
                                        burstLength = cell.BurstCounts[idx];

                                    pts.Add(new Recipes.XY(x, y) { Attenuator = attn, BurstCount = burstLength });
                                    idx++;
                                }
                        }
                    }
                    return pts;
                };

                // 4) 建立 runtime context
                var ctx = new RecipeRuntimeContext();
                ctx.Acs = _AcsControllerService;
                ctx.LaserProvider = () => CurrentLaser;
                ctx.EnergyMaxProvider = () => _EnergyMaxModule?.ControlVM?.EnergyMaxAdapter;
                ctx.BeamView = BeamViewControlVM.BeamViewAdapter;
                ctx.AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0;
                ctx.AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1;
                ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort;
                ctx.PathProvider = pathProvider;

                // 5) Load XAML + Validate + Compile + Enqueue
                var recipeFactory = new Recipes.RecipeFactory();
                var xamlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes", "AutoRun.xaml");
                var recipe = recipeFactory.LoadFromXaml(xamlPath);

                var errors = recipeFactory.Validate(recipe, ctx);
                if (errors != null && errors.Count > 0)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS,
                        "Initialize Recipe", "Validate Error",
                        string.Join("\r\n", errors)));
                    return;
                }

                foreach (var task in recipeFactory.Compile(recipe, ctx))
                    _FlowControl.AddTask(task);


                if (isUseLaser)
                {
                    AddLaserShutdownTask(laserSetting.WaveLength, delayValue, "FlowControl Start Setup, Laser Off");
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Run, "RunStop", "Run", 0, "SetLaser Run", 100));
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
                }

                if (Math.Abs(motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P0")?.Position_t1 ?? 0.0) >= 0.1)
                    _FlowControl.AddTask(new AcsMoveTask(
                        _AcsControllerService,
                        AxisT1, ACS.SPiiPlusNET.Axis.ACSC_NONE,
                        MotionTaskCommand.MoveTo_Position,
                        motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P0")?.Position_t1 ?? 0.0, 0.0,
                        true, "", default, TimeSpan.FromMilliseconds(delayValue), default));

                if (isUseLaser)
                {
                    _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Burst, "SetBurstLength", burstCount.ToString("0"), 0, $"Change Burst Count", 100));
                    _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Attenuator, $"SetAttnValue{laserSetting.Name}", laserSetting.Name, laserSetting.AttnValue, $"Set AttnValue to {laserSetting.AttnValue}", 100));
                    _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, "Wait", "", 0, "", 1000));
                    _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Burst, "SetBurstMode", "Continuous", 0, $"Change continuous mode to Trigger", 100));
                }

                double maxVel = Math.Max(velX, velY);
                foreach (var cell in EnabledRecipeManagers)
                    foreach (var segment in cell.RecipeDxfPathInfos)
                        for (int i = 0; i < segment.Vertices.Count - 1; i++)
                        {
                            var vertex = segment.Vertices[i];
                            var nextVertex = segment.Vertices[i + 1];
                            double dx = nextVertex.X - vertex.X;
                            double dy = nextVertex.Y - vertex.Y;
                            double distance = Math.Sqrt(dx * dx + dy * dy);
                            velX = Math.Max(Math.Abs(dx) / laserDelayAfterTriggerBurstCount * 1000, velX);
                            velY = Math.Max(Math.Abs(dy) / laserDelayAfterTriggerBurstCount * 1000, velY);
                        }
                _FlowControl.AddTask(new AcsMoveTask(
                    _AcsControllerService,
                    AxisX, AxisY, MotionTaskCommand.Set_Velocity,
                    maxVel, maxVel,
                    true, "", default, TimeSpan.FromMilliseconds(delayValue), default));

                var firstEnabledCell = EnabledRecipeManagers[0];
                AddMoveToPositionTasks(
                    firstEnabledCell.RecipeDxfPathInfos[0].Vertices[0].X + motion_XY_LaserOffset.Position_x,
                    firstEnabledCell.RecipeDxfPathInfos[0].Vertices[0].Y + motion_XY_LaserOffset.Position_y,
                    true, delayValue, delayValue);
                if (isUseLaser) _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Energy, "SetEnergyLevel", "Maximum", 0, "Measurement Energy Maximum", 100));

                bool is1stCorner = false;
                foreach (var cell in EnabledRecipeManagers)
                {
                    if (_FlowControlAbort || _FlowControlRunningAbort) break;
                    foreach (var segment in cell.RecipeDxfPathInfos)
                    {
                        if (_FlowControlAbort || _FlowControlRunningAbort) break;
                        for (int i = 0; i < segment.Vertices.Count; i++)
                        {
                            if (_FlowControlAbort || _FlowControlRunningAbort) break;
                            var vertex = segment.Vertices[i];
                            // 計算夾角，只有大於 15 度才等待
                            int waitDelay = 0;
                            if (i > 0 && i < segment.Vertices.Count - 1)
                            {
                                var prev = segment.Vertices[i - 1];
                                var curr = segment.Vertices[i];
                                var next = segment.Vertices[i + 1];

                                // 向量1: curr - prev
                                double v1x = curr.X - prev.X;
                                double v1y = curr.Y - prev.Y;
                                // 向量2: next - curr
                                double v2x = next.X - curr.X;
                                double v2y = next.Y - curr.Y;

                                double dot = v1x * v2x + v1y * v2y;
                                double mag1 = Math.Sqrt(v1x * v1x + v1y * v1y);
                                double mag2 = Math.Sqrt(v2x * v2x + v2y * v2y);

                                if (mag1 > 1e-6 && mag2 > 1e-6)
                                {
                                    double cosTheta = dot / (mag1 * mag2);
                                    cosTheta = Math.Max(-1, Math.Min(1, cosTheta)); // 避免超出範圍
                                    double angle = Math.Acos(cosTheta) * 180.0 / Math.PI;
                                    if (angle > 15 && !is1stCorner)
                                    {
                                        waitDelay = delayValue == 0 ? 1000 : delayValue;
                                        is1stCorner = true;
                                    }
                                    else if (is1stCorner)
                                    {
                                        is1stCorner = false;
                                    }
                                }
                            }
                            else
                            {
                                // 第一點或最後一點可視需求給予等待
                                waitDelay = delayValue == 0 ? 1000 : delayValue;
                            }

                            // 你的原本移動/任務邏輯
                            AddMoveToPositionTasks(
                                vertex.X + motion_XY_LaserOffset.Position_x,
                                vertex.Y + motion_XY_LaserOffset.Position_y,
                                true, (int)laserDelayAfterTrigger, waitDelay);
                        }
                    }
                }
                AddMoveToPositionTasks(
                    firstEnabledCell.RecipeDxfPathInfos[0].Vertices[firstEnabledCell.RecipeDxfPathInfos[0].Vertices.Count - 1].X + motion_XY_LaserOffset.Position_x,
                    firstEnabledCell.RecipeDxfPathInfos[0].Vertices[firstEnabledCell.RecipeDxfPathInfos[0].Vertices.Count - 1].Y + motion_XY_LaserOffset.Position_y,
                    true, delayValue, delayValue);
                _FlowControl.AddTask(new AcsMoveTask(
                    _AcsControllerService,
                    AxisX, AxisY,
                    MotionTaskCommand.Wait_Until_Position,
                    0.0, 0.0,
                    true, "", default, TimeSpan.FromMilliseconds(delayValue), default));
                if (isUseLaser) AddLaserShutdownTask(laserSetting.WaveLength, delayValue, "FlowControl Finish, Laser Off");
                _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Stop, "FlowControl Finish", TimeSpan.FromMilliseconds(10)));
                _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Reset, "FlowControl Finish, Reset count", TimeSpan.FromMilliseconds(10)));
            });

            FlowControlAutoRunCommand = new RelayCommand(_ =>
            {
                FlowControl_Insert_AutoRun();
            });

            LaserMeasurementAutoCommand = new RelayCommand(_ =>
            {
                _Messenger?.Send(new LogMessage(LogSource.UI, "功率量測", "Start", "進行功率量測"));

                #region Set Parameters

                _FlowControlAbort = false;
                _FlowControlRunningAbort = false;
                StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                StatusAlertWindowVM.ButtonType = 1;
                FlowControlHistory.Clear();

                var laserService = CurrentLaser;
                var laserSetting = SelectedLaserSettingItem?.Clone();
                var pwMeasurement = SelectedPWMeasurement?.Clone();
                var delayValue = RecipeManagePageVM.RP_Delay_Value;
                delayValue = delayValue == 0 ? 1000 : delayValue;
                var isUseLaser = true;
                var burstCount = laserSetting.LaserBurstCount;
                var isUseMotion = true;
                var isUseEnergyMax = true;
                var motionPositionsSnapshot = MotionPositionsDatas.Select(x => x.Clone()).ToList();
                var motion_T1_Position_P1 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P1")?.Position_t1 ?? 0.0;
                var motion_T1_Position_P0 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P0")?.Position_t1 ?? 0.0;
                var motion_XY_LaserOffset = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");

                #endregion

                _Messenger?.Send(new LogMessage(LogSource.SYS, "功率量測", "Device", "確認設備連線狀態"));

                #region Check Device Status

                if (!CheckDeviceConnections(isUseMotion, isUseLaser, false, isUseEnergyMax, out string errorMsg))
                {
                    StatusAlertWindowVM.AlertMessage = $"{errorMsg}，請確認設備狀態或按下OK繼續";
                    var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                    alertWindow.Owner = Application.Current.MainWindow; ;
                    alertWindow.ShowDialog();
                    if (!StatusAlertWindowVM.IsOKPressed)
                    {
                        return;
                    }
                }
                MotionDashboardViewModel.SetAxisDataAsDefault();
                _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Start, "FlowControl Start", TimeSpan.FromMilliseconds(10)));
                MotionDashboardViewModel.AxesEnabledCommand.Execute(null);

                PFCDataSeries.Clear();
                UpdateAllCharts(1);
                if (EnergyMaxControlVM != null)
                {
                    EnergyMaxControlVM.PFCDataSeries.Clear();
                    EnergyMaxControlVM.UpdateAllCharts();
                }

                #endregion

                _Messenger?.Send(new LogMessage(LogSource.SYS, "功率量測", "FlowControl", "添加相關任務"));
                if (isUseLaser)
                {
                    AddLaserShutdownTask(laserSetting.WaveLength, delayValue, "Measurement Start Setup, Laser Off");
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Run, "RunStop", "Run", 0, "SetLaser Run", 100));
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
                }
                _FlowControl.AddTask(new AcsMoveTask(
                    _AcsControllerService,
                    AxisT1, ACS.SPiiPlusNET.Axis.ACSC_NONE,
                    MotionTaskCommand.MoveTo_Position,
                    motion_T1_Position_P1, 0.0,
                    true, "", default, TimeSpan.FromMilliseconds(delayValue), default));


                if (isUseLaser)
                {
                    _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Burst, "SetBurstLength", burstCount.ToString("0"), 0, $"Change Burst Count", 100));
                    _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Burst, "SetBurstMode", "Continuous", 0, $"Change continuous mode to Trigger", 100));
                    _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, "Wait", "", 0, "", 1000));
                }

                if (isUseLaser) _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Energy, "SetEnergyLevel", "Maximum", 0, "Measurement Energy Maximum", delayValue));

                for (double curAttenValue = pwMeasurement.StartPW; curAttenValue <= pwMeasurement.EndPW; curAttenValue += pwMeasurement.IncrementalPW)
                {
                    if (isUseLaser)
                    {
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Attenuator, $"SetAttnValue{laserSetting.WaveLength}", laserSetting.WaveLength, curAttenValue, $"Measurement set AttnValue to {curAttenValue}", delayValue));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, laserSetting.WaveLength, "", 0, $"Measurement wait for emittedTime {pwMeasurement.EmittedTime}", (int)pwMeasurement.EmittedTime));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, laserSetting.WaveLength, "", 0, $"Measurement wait for measurement {pwMeasurement.MeasurementTime}", (int)pwMeasurement.MeasurementTime));
                    }
                    _FlowControl.AddTask(new EnergyMaxTask(_EnergyMaxModule?.ControlVM?.EnergyMaxAdapter, EnergyMaxTaskCommand.CallbackForUpdateValue, "CallbackForUpdateValue", delayValue));
                    if (isUseLaser)
                    {
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, laserSetting.WaveLength, "", 0, $"Measurement wait for cooling {pwMeasurement.CoolingTime}", (int)pwMeasurement.MeasurementTime));
                    }
                }
                if (isUseLaser)
                {
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
                    AddLaserShutdownTask(laserSetting.WaveLength, delayValue, "Measurement Finish, Laser Off");
                }
                _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Stop, "FlowControl Finish", TimeSpan.FromMilliseconds(10)));
                _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Reset, "FlowControl Finish, Reset count", TimeSpan.FromMilliseconds(10)));
            }, _ => !_IsBusy);

            LaserContinueTriggerCommand = new RelayCommand(_ =>
            {
                if (CurrentLaser != null)
                {
                    _Messenger?.Send(new LogMessage(LogSource.UI, "連續觸發", "Start", "進行連續觸發訊號"));

                    #region Set Parameters

                    _FlowControlAbort = false;
                    _FlowControlRunningAbort = false;
                    StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                    StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                    StatusAlertWindowVM.ButtonType = 1;
                    FlowControlHistory.Clear();

                    var laserService = CurrentLaser;
                    var laserSetting = SelectedLaserSettingItem?.Clone();
                    //var pwMeasurement = SelectedPWMeasurement?.Clone();
                    var delayValue = RecipeManagePageVM.RP_Delay_Value;
                    delayValue = delayValue == 0 ? 1000 : delayValue;
                    var isUseLaser = true;
                    var isUseMotion = true;
                    var isUseBeamView = true;
                    var motionPositionsSnapshot = MotionPositionsDatas.Select(x => x.Clone()).ToList();
                    var motion_T1_Position_P1 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P1")?.Position_t1 ?? 0.0;
                    var motion_T1_Position_P0 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P0")?.Position_t1 ?? 0.0;

                    #endregion

                    _Messenger?.Send(new LogMessage(LogSource.SYS, "連續觸發", "Device", "確認設備連線狀態"));

                    #region Check Device Status

                    if (!CheckDeviceConnections(isUseMotion, isUseLaser, isUseBeamView, false, out string errorMsg))
                    {
                        StatusAlertWindowVM.AlertMessage = $"{errorMsg}，請確認設備狀態或按下OK繼續";
                        var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                        alertWindow.Owner = Application.Current.MainWindow; ;
                        alertWindow.ShowDialog();
                        if (!StatusAlertWindowVM.IsOKPressed)
                        {
                            return;
                        }
                    }
                    MotionDashboardViewModel.SetAxisDataAsDefault();
                    _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Start, "FlowControl Start", TimeSpan.FromMilliseconds(10)));
                    MotionDashboardViewModel.AxesEnabledCommand.Execute(null);
                    PFCDataSeries.Clear();

                    #endregion

                    _Messenger?.Send(new LogMessage(LogSource.SYS, "連續觸發", "FlowControl", "添加相關任務"));
                    if (isUseLaser)
                    {
                        AddLaserShutdownTask(laserSetting.WaveLength, delayValue, "Measurement Start Setup, Laser Off");
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Run, "RunStop", "Run", 0, "SetLaser Run", 100));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
                    }
                    _FlowControl.AddTask(new AcsMoveTask(
                        _AcsControllerService,
                        AxisT1, ACS.SPiiPlusNET.Axis.ACSC_NONE,
                        MotionTaskCommand.MoveTo_Position,
                        motion_T1_Position_P1, 0.0,
                        true, "", default, TimeSpan.FromMilliseconds(delayValue), default));

                    if (isUseLaser)
                    {
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Burst, "SetBurstLength", "1", 0, $"Change Burst Count", 100));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Burst, "SetBurstMode", "Continuous", 0, $"Change continuous mode to Trigger", 100));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, "Wait", "", 0, "", 1000));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Energy, "SetEnergyLevel", "Adjustment", 0, "Measurement Energy Maximum", delayValue));
                    }
                    _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Stop, "FlowControl Finish", TimeSpan.FromMilliseconds(10)));
                    _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Reset, "FlowControl Finish, Reset count", TimeSpan.FromMilliseconds(10)));
                }
            }, _ => !_IsBusy);

            LaserProfileAutoCommand = new RelayCommand(_ =>
            {
                FlowControl_Insert_BeamView();
            });

            SaveLogFileCommand = new RelayCommand(_ =>
            {
                Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs"));
                LogMessageControlModel.SaveLogToFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs"));
            });

            ChangePreViewCommand = new RelayCommand(param =>
            {
                string flag = param as string;
                switch (flag)
                {
                    case "Laser.Control":
                        ViewLaserControl = true;
                        ViewLaserMeasurement = false;
                        break;
                    case "Laser.Measurement":
                        ViewLaserControl = false;
                        ViewLaserMeasurement = true;
                        return;
                }
            });

            _Messenger?.Send(new LogMessage(LogSource.SYS, "程式啟動初始化", "註冊Commands事件", "DONE"));
        }

        private void InitializeIOControls()
        {
            AlertTowerUserControlModel = new AlertTowerControlModel(_Messenger);
            AlertTowerUserControlModel.StateCode = 0; // 初始狀態

            var dioSettings = LoadDioSettings();
            _IOControlModule = new IOControlModule(_Messenger, dioSettings, IOControlVendor.Advantech, IOControlBoardType.PCIe, IntervalTime);
            _IOControlModule.StatusChanged += OnIOControlStatusChanged;

            IOCardName = $"{_Config.BoardName},BID#{_Config.BoardIndex}";

            bool opened = false;
            try
            {
                IOControlInputHeader = $"{IOCardName} DI";
                IOControlOutputHeader = $"{IOCardName} DO";
                opened = _IOControlModule.Open(IOCardName);
                if (opened)
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "嘗試連線", IOCardName, $"{IOCardName} OK"));
                else
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "嘗試連線", IOCardName, $"{IOCardName} Fail"));
            }
            catch (Exception ex)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "IO卡開啟失敗", $"{IOCardName}", ex.Message));
            }

            foreach (var model in DOPorts)
            {
                model.SetValueCommand = new RelayCommand(_ =>
                {
                    ToggleDO(model.Port, model.Bit);
                }, _ => _IOControlModule.IsOpen);
            }
        }

        private void InitializeMotionControls()
        {
            MotionSettingDatas = _DataBaseModule.ReloadMotionSettings();
            MotionPositionsDatas = _DataBaseModule.ReloadMotionPositions();

            MotionStatus = new ObservableCollection<MotionSettingModel>(MotionSettingDatas.Where(_ => _.Type == "STATUS"));
            MotionPositionData = new ObservableCollection<MotionPositionsModel>(MotionPositionsDatas);

            MotionDashboardViewModel = new MotionDashboardControlModel(_Messenger, _AcsControllerService)
            {
                LowSpeedWarningThreshold = 5,
                LowSpeedWarningMessage = "會需要較長時間loading!",
                LowSpeedWarningTitle = "警告"
            };

            var axisT1Data = MotionDashboardViewModel.AxisDatas.FirstOrDefault(x => x.AxisNo == AxisT1);
            var T1_Pos_P0 = MotionPositionsDatas.FirstOrDefault(x => x.Name == "T1_Pos_P0");
            var T1_Pos_P1 = MotionPositionsDatas.FirstOrDefault(x => x.Name == "T1_Pos_P1");
            if (null != axisT1Data && null != axisT1Data && null != T1_Pos_P0 && null != T1_Pos_P1)
            {
                axisT1Data.TargetPosition_0 = T1_Pos_P0.Position_t1;
                axisT1Data.TargetPosition_1 = T1_Pos_P1.Position_t1;
            }

            EngStageGoCommand = new RelayCommand(_ =>
            {
                if (null != SelectedMotionPosition && null != MotionDashboardViewModel && MotionDashboardViewModel.IsConnected)
                {
                    var Parameters = new Dictionary<string, string>()
                        {
                            { "PositionX", SelectedMotionPosition.Position_x.ToString("0.000") },
                            { "PositionY", SelectedMotionPosition.Position_y.ToString("0.000") },
                            { "PositionZ", SelectedMotionPosition.Position_z.ToString("0.000") },
                            { "PositionR", SelectedMotionPosition.Position_r.ToString("0.000") },
                            { "PositionT1", SelectedMotionPosition.Position_t1.ToString("0.000") },
                            { "IsRelative", "True" }
                        };
                    var moveToPointmsg = new MotionTaskCommandMessage(nameof(EngStageGoCommand),
                                                                      MotionTaskCommand.MoveTo_Position_Axes,
                                                                      Parameters);
                    _Messenger.Send(moveToPointmsg);
                }
            });

            EngStagePointCommand = new RelayCommand(_ =>
            {
                if (_ is EngStageSubPageEnum flag)
                {
                    if (null != SelectedMotionPosition && null != MotionDashboardViewModel && MotionDashboardViewModel.IsConnected)
                    {
                        switch (flag)
                        {
                            case EngStageSubPageEnum.Add:
                                {
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Add", $"({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue}, {MotionDashboardViewModel.StagePosZ}) ({MotionDashboardViewModel.StagePosR}) ({MotionDashboardViewModel.StagePosT1})"));
                                    var newModel = new MotionPositionsModel()
                                    {
                                        Name = $"Point{MotionPositionData.Count + 1}",
                                        Position_x = MotionDashboardViewModel.StagePosXValue,
                                        Position_y = MotionDashboardViewModel.StagePosYValue,
                                        Position_z = MotionDashboardViewModel.StagePosZValue,
                                        Position_r = MotionDashboardViewModel.StagePosRValue,
                                        Position_t1 = MotionDashboardViewModel.StagePosT1Value,
                                        Type = 0
                                    };
                                    _DataBaseModule.AddMotionPosition(newModel);
                                    MotionPositionsDatas = _DataBaseModule.ReloadMotionPositions();
                                    break;
                                }
                            case EngStageSubPageEnum.Set:
                                {
                                    MotionPositionsModel refPosition = MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
                                    switch (SelectedMotionPosition.Name)
                                    {
                                        case "XY_Pos_CameraOffset":
                                        case "XY_Pos_PrecitechOffset":
                                            {
                                                _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", $"Set {SelectedMotionPosition.Name}", $"({SelectedMotionPosition.Position_x}, {SelectedMotionPosition.Position_y}) > ({MotionDashboardViewModel.StagePosXValue - refPosition.Position_x}, {MotionDashboardViewModel.StagePosYValue - refPosition.Position_y})"));
                                                SelectedMotionPosition.Position_x = MotionDashboardViewModel.StagePosXValue - refPosition.Position_x;
                                                SelectedMotionPosition.Position_y = MotionDashboardViewModel.StagePosYValue - refPosition.Position_y;
                                                break;
                                            }
                                        case "XY_Pos_LaserOffset":
                                            {
                                                _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", $"Set {SelectedMotionPosition.Name}", $"({SelectedMotionPosition.Position_x}, {SelectedMotionPosition.Position_y}) > ({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue})"));
                                                SelectedMotionPosition.Position_x = MotionDashboardViewModel.StagePosXValue;
                                                SelectedMotionPosition.Position_y = MotionDashboardViewModel.StagePosYValue;
                                                break;
                                            }
                                        default:
                                            {
                                                switch (SelectedMotionPosition.Type)
                                                {
                                                    case 1://XY
                                                        {
                                                            SelectedMotionPosition.Position_x = MotionDashboardViewModel.StagePosXValue;
                                                            SelectedMotionPosition.Position_y = MotionDashboardViewModel.StagePosYValue;
                                                            _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Set", $"({SelectedMotionPosition.Position_x}, {SelectedMotionPosition.Position_y}) > ({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue})"));
                                                            break;
                                                        }
                                                    case 2://Z
                                                        {
                                                            SelectedMotionPosition.Position_z = MotionDashboardViewModel.StagePosZValue;
                                                            _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Set", $"({SelectedMotionPosition.Position_z}) > ({MotionDashboardViewModel.StagePosZ})"));
                                                            break;
                                                        }
                                                    case 3://R
                                                        {
                                                            SelectedMotionPosition.Position_r = MotionDashboardViewModel.StagePosRValue;
                                                            _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Set", $"({SelectedMotionPosition.Position_r}) > ({MotionDashboardViewModel.StagePosR})"));
                                                            break;
                                                        }
                                                    case 4://T1
                                                        {
                                                            SelectedMotionPosition.Position_t1 = MotionDashboardViewModel.StagePosT1Value;
                                                            _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Set", $"({SelectedMotionPosition.Position_t1}) > ({MotionDashboardViewModel.StagePosT1})"));
                                                            break;
                                                        }
                                                }
                                                break;
                                            }
                                    }
                                    break;
                                }
                            case EngStageSubPageEnum.GO:
                                {
                                    switch (SelectedMotionPosition.Type)
                                    {
                                        case 1://XY
                                            {
                                                if (SelectedMotionPosition.Name == "XY_Pos_LaserOffset")
                                                {
                                                    MotionToolLastMotion = "Laser";
                                                }
                                                _AcsControllerService.MoveAxesToPoint(new ACS.SPiiPlusNET.Axis[] { AxisX, AxisY, ACS.SPiiPlusNET.Axis.ACSC_NONE }, new double[] { SelectedMotionPosition.Position_x, SelectedMotionPosition.Position_y, 0 });
                                                _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "GO", $"({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue}) > ({SelectedMotionPosition.Position_x}, {SelectedMotionPosition.Position_y})"));
                                                break;
                                            }
                                        case 2://Z
                                            {
                                                _AcsControllerService.MoveToPoint(AxisZ, SelectedMotionPosition.Position_z, false);
                                                _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "GO", $"({MotionDashboardViewModel.StagePosZ}) > ({SelectedMotionPosition.Position_z})"));
                                                break;
                                            }
                                        case 3://R
                                            {
                                                _AcsControllerService.MoveToPoint(AxisR, SelectedMotionPosition.Position_r, false);
                                                _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "GO", $"({MotionDashboardViewModel.StagePosR}) > ({SelectedMotionPosition.Position_r})"));
                                                break;
                                            }
                                        case 4://T1
                                            {
                                                _AcsControllerService.MoveToPoint(AxisT1, SelectedMotionPosition.Position_t1, false);
                                                _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "GO", $"({MotionDashboardViewModel.StagePosT1}) > ({SelectedMotionPosition.Position_t1})"));
                                                break;
                                            }
                                    }
                                    break;
                                }
                            case EngStageSubPageEnum.Save:
                                {
                                    if (HasPointValidationError)
                                    {
                                        _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Save", "Point 清單有欄位格式不合法，已禁止儲存"));
                                        break;
                                    }

                                    _DataBaseModule.SyncMotionPositions(MotionPositionsDatas);

                                    axisT1Data = MotionDashboardViewModel.AxisDatas.FirstOrDefault(x => x.AxisNo == AxisT1);
                                    T1_Pos_P0 = MotionPositionsDatas.FirstOrDefault(x => x.Name == "T1_Pos_P0");
                                    T1_Pos_P1 = MotionPositionsDatas.FirstOrDefault(x => x.Name == "T1_Pos_P1");
                                    if (null != T1_Pos_P0 && null != T1_Pos_P1)
                                    {
                                        axisT1Data.TargetPosition_0 = T1_Pos_P0.Position_t1;
                                        axisT1Data.TargetPosition_1 = T1_Pos_P1.Position_t1;
                                    }
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Save", "MotionPositionsDatas已同步到資料庫"));
                                    break;
                                }
                            case EngStageSubPageEnum.Renew:
                                {
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Renew", $"({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue}, {MotionDashboardViewModel.StagePosZ}) > ({SelectedMotionPosition.Position_x}, {SelectedMotionPosition.Position_y}, {SelectedMotionPosition.Position_z})"));
                                    SelectedMotionPosition = null;
                                    MotionPositionsDatas = _DataBaseModule.ReloadMotionPositions();
                                    break;
                                }
                            case EngStageSubPageEnum.Delete:
                                {
                                    _DataBaseModule.DeleteMotionPosition(SelectedMotionPosition.Name);
                                    MotionPositionsDatas = _DataBaseModule.ReloadMotionPositions();
                                    SelectedMotionPosition = null;
                                    break;
                                }
                        }
                    }
                }
            });

            MotionToolLastMotion = string.Empty;

            EngSubPageMotionCustomizeCommand = new RelayCommand(_ =>
            {
                if (_ is string cmd)
                {
                    MotionPositionsModel lastPosBase = new MotionPositionsModel();
                    switch (MotionToolLastMotion)
                    {
                        case "Camera":
                            {
                                lastPosBase = MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_CameraOffset");
                                break;
                            }
                        case "Precitech":
                            {
                                lastPosBase = MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_PrecitechOffset");
                                break;
                            }
                        case "Laser":
                        default:
                            {
                                break;
                            }
                    }
                    MotionPositionsModel nextPosBase = new MotionPositionsModel();
                    switch (cmd)
                    {
                        case "Camera":
                            {
                                nextPosBase = MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_CameraOffset");
                                break;
                            }
                        case "Precitech":
                            {
                                nextPosBase = MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_PrecitechOffset");
                                break;
                            }
                        case "Laser":
                        default:
                            {
                                MotionToolLastMotion = "Laser";
                                break;
                            }
                    }
                    MotionToolLastMotion = cmd;
                    nextPosBase = new MotionPositionsModel()
                    {
                        Position_x = nextPosBase.Position_x - lastPosBase.Position_x,
                        Position_y = nextPosBase.Position_y - lastPosBase.Position_y,
                    };
                    _AcsControllerService.MoveAxesToPoint(new ACS.SPiiPlusNET.Axis[] { AxisX, AxisY, ACS.SPiiPlusNET.Axis.ACSC_NONE }, new double[] { MotionDashboardViewModel.StagePosXValue + nextPosBase.Position_x, MotionDashboardViewModel.StagePosYValue + nextPosBase.Position_y, 0 });
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "GO", $"({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue}) > ({MotionDashboardViewModel.StagePosXValue + nextPosBase.Position_x}, {MotionDashboardViewModel.StagePosYValue + nextPosBase.Position_y})"));
                }
            });

            Mapping2D_MapFuncCommand = new RelayCommand(_ =>
            {
                //須重新設計
                return;
                if (_AcsControllerService.IsConnected && _ is string flag)
                {
                    string BufferTEXT = string.Empty;
                    if (flag == "Close")
                    {
                        if (Mapping2D_ZoneListSelectedIndex == 0)
                        {
                        }
                        else if (Mapping2D_ZoneListSelectedIndex == 1)
                        {
                            BufferTEXT = $@"ERRORMAPOFF 0, MapZone_0
                                            ERRORMAPOFF 2, MapZone_0
                                            ERRORMAPOFF 0, MapZone_1
                                            ERRORMAPOFF 2, MapZone_1

                                            STOP";
                        }
                        else if (Mapping2D_ZoneListSelectedIndex == 2)
                        {
                            BufferTEXT = $@"ERRORMAPOFF 0, MapZone_2
                                            ERRORMAPOFF 2, MapZone_2
                                            ERRORMAPOFF 0, MapZone_3
                                            ERRORMAPOFF 2, MapZone_3

                                            STOP";
                        }
                    }
                    else if (flag == "Open")
                    {
                        _AcsControllerService.Command($"INIPOSX = {Mapping2D_StartX}");
                        _AcsControllerService.Command($"INIPOSY = {Mapping2D_StartY}");
                        if (Mapping2D_ZoneListSelectedIndex == 0)
                        {
                        }
                        else if (Mapping2D_ZoneListSelectedIndex == 1)
                        {
                            BufferTEXT = $@"int WaitTime = 500
                                            enable (0,2)
                                            ptp/ve (0,2), INIPOSX, INIPOSY, INIVEL
                                            wait WaitTime

                                            int CorrAx_X = 0
                                            int CorrAx_Y = 2
                                            int MapZone0_RefAx_0 = 0
                                            int MapZone0_RefAx_1 = 2
                                            int MapZone1_RefAx_0 = 0
                                            int MapZone1_RefAx_1 = 2

                                            ERRORMAPN2D/a (CorrAx_X,0), MapZone_0, MAPZONE0_REFAX0_POSES_SPC, MAPZONE0_REFAX1_POSES_SPC, MAPZONE0_CORRECTIONTABLE_SPC, MapZone0_RefAx_0, MapZone0_RefAx_1
                                            ERRORMAPON CorrAx_X, MapZone_0

                                            ERRORMAPN2D/a (CorrAx_Y,0), MapZone_1, MAPZONE1_REFAX0_POSES_SPC, MAPZONE1_REFAX1_POSES_SPC, MAPZONE1_CORRECTIONTABLE_SPC, MapZone1_RefAx_0, MapZone1_RefAx_1
                                            ERRORMAPON CorrAx_Y, MapZone_1

                                            STOP";
                        }
                        else if (Mapping2D_ZoneListSelectedIndex == 2)
                        {
                            BufferTEXT = $@"int WaitTime = 500
                                            enable (0,2)
                                            ptp/ve (0,2), INIPOSX, INIPOSY, INIVEL
                                            wait WaitTime

                                            int CorrAx_X = 0
                                            int CorrAx_Y = 2
                                            int MapZone2_RefAx_0 = 0
                                            int MapZone2_RefAx_1 = 2
                                            int MapZone3_RefAx_0 = 0
                                            int MapZone3_RefAx_1 = 2

                                            ERRORMAPN2D/a (CorrAx_X,0), MapZone_2, MAPZONE2_REFAX0_POSES_SPC, MAPZONE2_REFAX1_POSES_SPC, MAPZONE0_CORRECTIONTABLE_SPC, MapZone2_RefAx_0, MapZone2_RefAx_1
                                            ERRORMAPON CorrAx_X, MapZone_2

                                            ERRORMAPN2D/a (CorrAx_Y,0), MapZone_3, MAPZONE3_REFAX0_POSES_SPC, MAPZONE3_REFAX1_POSES_SPC, MAPZONE1_CORRECTIONTABLE_SPC, MapZone3_RefAx_0, MapZone3_RefAx_1
                                            ERRORMAPON CorrAx_Y, MapZone_3

                                            STOP";
                        }
                    }
                    _AcsControllerService.WriteRunBuffer(BufferTEXT, 5);
                }
            });

            Mapping2D_MapStartCommand = new RelayCommand(async _ =>
            {
                //須重新設計
                return;
                VisionControlVM.StartAcquisition();
                if (_AcsControllerService.IsConnected && _ is string flag)
                {
                    bool IsWrite = flag == "Write";
                    _MappingModel = new MappingModel(_AcsControllerService, _Messenger);
                    Mapping2D_MapStart_Act_CanAbort = true;
                    Mapping2D_MapStart_Act_CanPre = false;
                    Mapping2D_MapStart_Act_CanNext = true;

                    Mapping2D_Current_Row = 0;
                    Mapping2D_Current_Col = 0;

                    Mapping2D_Current_Msg = $"移動到參考點 ({Mapping2D_StartX}, {Mapping2D_StartY})";
                    _AcsControllerService.MoveAxesToPoint(new ACS.SPiiPlusNET.Axis[] { AxisX, AxisY, ACS.SPiiPlusNET.Axis.ACSC_NONE }, new double[] { Mapping2D_StartX, Mapping2D_StartY, 0 });
                    Mapping2D_Current_Msg = $"請確認視覺中心位於Mark中心後按下Next";
                    HaltMapping2DProcess = true; while (HaltMapping2DProcess) { await Task.Delay(100); }
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Mapping2D_MapStartCommand", "2D Mapping Info", $"Update Start Pos:({Mapping2D_StartX}, {Mapping2D_StartY}) > ({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue})"));
                    if (IsWrite)
                    {
                        Mapping2D_StartX = MotionDashboardViewModel.StagePosXValue;
                        Mapping2D_StartY = MotionDashboardViewModel.StagePosYValue;
                    }

                    _MappingModel.InitialRefferencePointArray(Mapping2D_StartX, Mapping2D_StartY, Mapping2D_PitchX, Mapping2D_PitchY, Mapping2D_CountX, Mapping2D_CountY);
                    Mapping2D_Current_Msg = $"初始化座標陣列 {Mapping2D_CountX}x{Mapping2D_CountY} 完成";

                    string outputFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs", $"Mapping2D_{DateTime.Now:yyyyMMdd}.csv");
                    if (!IsWrite)
                    {
                        outputFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs", $"Mapping2D_Check{DateTime.Now:yyyyMMdd}.csv");
                    }
                    if (File.Exists(outputFile)) File.Delete(outputFile);
                    File.WriteAllText(outputFile, "RefX,RefY,StageX,StageY,DeltaX,DeltaY\r\n");
                    double x = Mapping2D_StartX;
                    double y = Mapping2D_StartY;
                    for (Mapping2D_Current_Row = 0; Mapping2D_Current_Row < Mapping2D_CountY; Mapping2D_Current_Row++)
                    {
                        y = _MappingModel.Ref_1D_Y_PointArray[Mapping2D_Current_Row];
                        Mapping2D_Current_Msg = $"移動到 ({Mapping2D_Current_Col}, {Mapping2D_Current_Row}) : ({x}, {y})";
                        _FlowControl.AddTask(new AcsMoveTask(
                            _AcsControllerService,
                            AxisY, ACS.SPiiPlusNET.Axis.ACSC_NONE,
                            MotionTaskCommand.MoveTo_Position,
                            y, 0.0,
                            true, "", default, TimeSpan.FromMilliseconds(1000), default));
                        _FlowControl.AddTask(new AcsMoveTask(
                            _AcsControllerService,
                            AxisX, AxisY,
                            MotionTaskCommand.Wait_Until_Position,
                            0.0, 0.0,
                            true, "", default, TimeSpan.FromMilliseconds(1000), default));
                        if (IsWrite)
                        {
                            if (Mapping2D_ZoneListSelectedIndex == 0)
                            {
                            }
                            else if (Mapping2D_ZoneListSelectedIndex == 1)
                            {
                                _AcsControllerService.Command($"MAPZONE0_REFAX1_POSES_SPC({Mapping2D_Current_Row}) = {y}");
                                _AcsControllerService.Command($"MAPZONE1_REFAX1_POSES_SPC({Mapping2D_Current_Row}) = {y}");
                            }
                            else if (Mapping2D_ZoneListSelectedIndex == 2)
                            {
                                _AcsControllerService.Command($"MAPZONE2_REFAX1_POSES_SPC({Mapping2D_Current_Row}) = {y}");
                                _AcsControllerService.Command($"MAPZONE3_REFAX1_POSES_SPC({Mapping2D_Current_Row}) = {y}");
                            }
                        }
                        for (Mapping2D_Current_Col = 0; Mapping2D_Current_Col < Mapping2D_CountX; Mapping2D_Current_Col++)
                        {
                            x = _MappingModel.Ref_1D_X_PointArray[Mapping2D_Current_Col];
                            Mapping2D_Current_Msg = $"移動到 ({Mapping2D_Current_Col}, {Mapping2D_Current_Row}) : ({x}, {y})";
                            _FlowControl.AddTask(new AcsMoveTask(
                                _AcsControllerService,
                                AxisX, ACS.SPiiPlusNET.Axis.ACSC_NONE,
                                MotionTaskCommand.MoveTo_Position,
                                x, 0.0,
                                true, "", default, TimeSpan.FromMilliseconds(1000), default));
                            _FlowControl.AddTask(new AcsMoveTask(
                                _AcsControllerService,
                                AxisX, AxisY,
                                MotionTaskCommand.Wait_Until_Position,
                                0.0, 0.0,
                                true, "", default, TimeSpan.FromMilliseconds(1000), default));
                            if (IsWrite)
                            {
                                if (Mapping2D_ZoneListSelectedIndex == 0)
                                {
                                }
                                else if (Mapping2D_ZoneListSelectedIndex == 1)
                                {
                                    _AcsControllerService.Command($"MAPZONE2_REFAX0_POSES_SPC({Mapping2D_Current_Col}) = {x}");
                                    _AcsControllerService.Command($"MAPZONE3_REFAX0_POSES_SPC({Mapping2D_Current_Col}) = {x}");
                                }
                                else if (Mapping2D_ZoneListSelectedIndex == 2)
                                {
                                    _AcsControllerService.Command($"MAPZONE2_REFAX0_POSES_SPC({Mapping2D_Current_Col}) = {x}");
                                    _AcsControllerService.Command($"MAPZONE3_REFAX0_POSES_SPC({Mapping2D_Current_Col}) = {x}");
                                }
                            }

                            Mapping2D_Current_Msg = $"請確認視覺中心位於Mark中心後按下Next";
                            HaltMapping2DProcess = true; while (HaltMapping2DProcess) { await Task.Delay(100); }
                            var deltaX = MotionDashboardViewModel.StagePosXValue - x;
                            var deltaY = MotionDashboardViewModel.StagePosYValue - y;
                            _MappingModel.Delta_X_Array[Mapping2D_Current_Col + Mapping2D_Current_Row * Mapping2D_CountY] = deltaX;
                            _MappingModel.Delta_Y_Array[Mapping2D_Current_Col + Mapping2D_Current_Row * Mapping2D_CountY] = deltaY;
                            File.AppendAllText(outputFile, $"{x}\t{y}\t{MotionDashboardViewModel.StagePosXValue}\t{MotionDashboardViewModel.StagePosYValue}\t{deltaX}\t{deltaY}\r\n");
                            if (IsWrite)
                            {
                                if (Mapping2D_ZoneListSelectedIndex == 0)
                                {
                                }
                                else if (Mapping2D_ZoneListSelectedIndex == 1)
                                {
                                    _AcsControllerService.Command($"MAPZONE0_CORRECTIONTABLE_SPC({Mapping2D_Current_Row})({Mapping2D_Current_Col}) = {x}");
                                    _AcsControllerService.Command($"MAPZONE1_CORRECTIONTABLE_SPC({Mapping2D_Current_Row})({Mapping2D_Current_Col}) = {y}");
                                }
                                else if (Mapping2D_ZoneListSelectedIndex == 2)
                                {
                                    _AcsControllerService.Command($"MAPZONE2_CORRECTIONTABLE_SPC({Mapping2D_Current_Row})({Mapping2D_Current_Col}) = {x}");
                                    _AcsControllerService.Command($"MAPZONE3_CORRECTIONTABLE_SPC({Mapping2D_Current_Row})({Mapping2D_Current_Col}) = {y}");
                                }
                            }
                            if (!Mapping2D_MapStart_Act_CanAbort) break;
                            await Task.Delay(100);
                        }
                        if (!Mapping2D_MapStart_Act_CanAbort) break;
                        await Task.Delay(100);
                    }
                    _MappingModel.WriteMapZoneToACS(out string msg);
                }
            });

            Mapping2D_MapStart_Act = new RelayCommand(param =>
            {
                //須重新設計
                return;
                if (param is string cmd)
                {
                    if (cmd == "Next")
                    {
                        HaltMapping2DProcess = false;
                    }
                    else if (cmd == "Pre")
                    {
                        if (Mapping2D_Current_Col > 0)
                        {
                            Mapping2D_Current_Col--;
                        }
                        else if (Mapping2D_Current_Row > 0)
                        {
                            Mapping2D_Current_Row--;
                            Mapping2D_Current_Col = Mapping2D_CountX - 1;
                        }
                        HaltMapping2DProcess = false;
                    }
                    else if (cmd == "Abort")
                    {
                        //取消整個動作
                        HaltMapping2DProcess = false;
                        Mapping2D_MapStart_Act_CanAbort = false;
                        Mapping2D_MapStart_Act_CanPre = false;
                        Mapping2D_MapStart_Act_CanNext = false;
                        Mapping2D_Current_Msg = $"已取消2D Mapping動作";
                    }
                }
            }, o => Mapping2D_MapStart_Act_CanAbort);
        }

        private void InitializeVisionControls()
        {
            VisionControlVM = new VisionUserControlModel(_Messenger, _Config.VisionCameraType);
            VisionControlVM.UseSupportLine = UseSupprtLine;
            VisionControlVM.PropertyChanged += VisionControlVM_PropertyChanged;
            VisionControlVM.Connect();
            OnPropertyChanged(nameof(IsVisionControlConnected));

            UseEagleView = _Config.UseEagleView;
            if (UseEagleView)
            {
                RealSenseControlVM = new RealSenseControlModel(_Messenger);
                RealSenseControlVM.PropertyChanged += RealSenseControlVM_PropertyChanged;
                RealSenseControlVM.Connect();
                OnPropertyChanged(nameof(IsRealsenseConnected));
            }

            LighControlIPAddress = _Config.LightControlIpAddress;
            LighControlChannelCount = _Config.LightControlChannelCount;
            LighControlValue_0 = _Config.GetLightControlChannelDefault(0);
            LighControlValue_1 = _Config.GetLightControlChannelDefault(1);
            LighControlValue_2 = _Config.GetLightControlChannelDefault(2);
            LighControlValue_3 = _Config.GetLightControlChannelDefault(3);

            OPTLightControlModel = new OPTLightControlModel();
            OPTLightControlModel.Connect(LighControlIPAddress);
            OnPropertyChanged(nameof(IsLightControlConnected));
            if (OPTLightControlModel.IsConnected)
            {
                for (int i = 0; i < LighControlChannelCount && i < _LighControlValueDefault.Length; i++)
                {
                    _LighControlValueDefault[i] = _Config.GetLightControlChannelDefault(i);
                    if (OPTLightControlModel.TurnLight(i + 1, true))
                    {
                        OPTLightControlModel.SetLight(i + 1, _LighControlValue[i]);
                    }
                }
            }
        }

        private void InitializeSerialControls()
        {
            IsNeedReconnect = _Config.PressureMeterNeedReconnect; //PressureMeterFile.GetKeyValue("PressureMeter", "reconnect", "1") == "1";

            string[] sp = _Config.PressureMeterDevParameter.Split(';');
            //"COM10;9600;0;0;1,2,3,4,5,6,7,8,10;1,1,1,1,1,1,1,1,2"
            if (sp.Length == 7)
            {
                var serialConfig = new SerialConfig
                {
                    PortName = sp[0],
                    BaudRate = int.Parse(sp[1]),
                    Parity = System.IO.Ports.Parity.None,
                    DataBits = 8,
                    StopBits = System.IO.Ports.StopBits.One,
                    PackageType = EnumPackageType.ModbusRTU,
                    // NewLine 在新版透過 Tail/EndData 設定
                };
                SerialConfig = serialConfig;

                var adapt = AdaptFactory.Create(serialConfig);
                _SerialControl = new SerialControlService(adapt);
                SerialControlService = _SerialControl;

                _SerialControlIDs.Clear();
                string[] deviceID = sp[4].Split(','); // "1,2,3,4,5,6,7,8,10"
                //string[] deviceTitle = sp[6].Split(',');
                int idx = 0;
                foreach (var cell in deviceID)
                {
                    _SerialControlIDs.Add(int.Parse(cell));
                    var serialControlModel = new SerialControlPaserModels() { };
                    if (idx < GaugeLimitDatas.Count)
                    {
                        //serialControlModel.Title = deviceTitle[idx].Replace("\"","");
                        serialControlModel.Title = GaugeLimitDatas[idx].Name;
                        idx++;
                    }
                    serialControlModel.Value = 0;
                    serialControlModel.ConditionMin = GaugeLimitDatas[idx].Low;
                    serialControlModel.ConditionMax = GaugeLimitDatas[idx].High;
                    _SerialControlValues.Add(serialControlModel);//GaugeLimitDatas
                }

                //SerialControlService.DataReceivedByte += serialDataReceivedHandler;
                //IsSerialControlOpend = SerialControlService.Open(SerialConfig);
                if (_SerialControl.Adapt is Win_SerialControl_DLL.Adapt.SerialComportAdapt serialAdapt)
                {
                    serialAdapt.DataReceived += (s, e) => serialDataReceivedHandler(s, e.Data);
                }

                IsSerialControlOpend = Task.Run(() => _SerialControl.ConnectAsync()).Result;

                if (_serialPollingTimer != null)
                {
                    _serialPollingTimer.Stop();
                    _serialPollingTimer = null;
                }

                _serialPollingTimer = new DispatcherTimer();
                _serialPollingTimer.Interval = TimeSpan.FromMilliseconds(66);
                _serialPollingTimer.Tick += async (s, e) =>
                {
                    if (_Disposed)
                        return;
                    if (_IsSerialPolling) return;
                    _IsSerialPolling = true;

                    try
                    {
                        await Task.Run(async () =>
                        {
                            IsSerialControlOpend = SerialControlService.IsOpen;
                            if (IsSerialControlOpend)
                            {
                                foreach (var cell in _SerialControlIDs)
                                {
                                    if (IsSerialControlOpend)
                                    {
                                        // ModbusReadHoldingRegisters 需透過 IModbusAdapt 擴充
                                        if (_SerialControl.Adapt is Win_SerialControl_DLL.Interface.IModbusAdapt modbusAdapt)
                                        {
                                            if (cell > 8)
                                                await modbusAdapt.ReadHoldingRegistersAsync((byte)cell, 0, 4, 2);
                                            else
                                                await modbusAdapt.ReadHoldingRegistersAsync((byte)cell, 0, 4);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                if (SerialControlService.IsOpen)
                                    await _SerialControl.DisconnectAsync();
                                if (IsNeedReconnect)
                                {
                                    Thread.Sleep(100);
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Serial已斷線", $"Port{SerialConfig.PortName} 嘗試重連", $"Port{SerialConfig.PortName} 嘗試重連"));
                                    IsSerialControlOpend = await _SerialControl.ConnectAsync();
                                }
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "Serial讀取錯誤", ex.Message, ""));
                    }
                    finally
                    {
                        _IsSerialPolling = false;
                    }
                };
                _serialPollingTimer.Start();
            }
            _LaserControlValues.Clear();
            _LaserControlValues.Add(new SerialControlPaserModels() { Title = "雷射頭底板溫度", Value = 0, ConditionMin = 0, ConditionMax = 100 });
            _LaserControlValues.Add(new SerialControlPaserModels() { Title = "雷射模組組溫度", Value = 0, ConditionMin = 0, ConditionMax = 100 });
            _LaserControlValues.Add(new SerialControlPaserModels() { Title = "雷射CPU溫度", Value = 0, ConditionMin = 0, ConditionMax = 100 });
            _LaserControlValues.Add(new SerialControlPaserModels() { Title = "雷射二極體溫度", Value = 0, ConditionMin = 0, ConditionMax = 100 });
            _LaserControlValues.Add(new SerialControlPaserModels() { Title = "雷射SHG溫度", Value = 0, ConditionMin = 0, ConditionMax = 100 });
            _LaserControlValues.Add(new SerialControlPaserModels() { Title = "雷射THG溫度", Value = 0, ConditionMin = 0, ConditionMax = 100 });
        }

        private void InitializeRemoteControls()
        {
            if (!SpPageEnabled_SuperbCON)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "程式啟動初始化", "初始化_RCMModel", $"RCM OFF"));
                return;
            }
            _RCMModel = new RemoteControlModel();

            _RCMModel.Connect(IPAddress.Loopback);
            string rtn = string.Empty;
            if (_RCMModel.IsConnected) _RCMModel.ConnectedToHardware(ref rtn);
            if (!string.IsNullOrEmpty(rtn))
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "程式啟動初始化", "初始化_RCMModel 異常", $"{rtn}"));
            }
            if (_RemoteControlPollingTimer != null)
            {
                _RemoteControlPollingTimer.Stop();
                _RemoteControlPollingTimer = null;
            }

            _RemoteControlPollingTimer = new DispatcherTimer();
            _RemoteControlPollingTimer.Interval = TimeSpan.FromMilliseconds(66);
            _RemoteControlPollingTimer.Tick += async (s, e) =>
            {
                if (_Disposed)
                    return;
                if (_IsRemoteControlPolling) return;
                _IsRemoteControlPolling = true;
                try
                {
                    await Task.Run(() =>
                    {
                        IsRemoteControlOpend = _RCMModel.IsConnected;
                        if (IsRemoteControlOpend)
                        {
                            RemoteControlStatus = _RCMModel.Status();
                        }
                        else
                        {
                            if (IsNeedReconnect || true)
                            {
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "RemoteControl已斷線", $"IP : {IPAddress.Loopback} 嘗試重連", $"IP : {IPAddress.Loopback} 嘗試重連"));

                                if (!_RCMModel.CheckAppAlive())
                                {
                                    _RCMModel.ExecuteApp();
                                }
                                _RCMModel.Connect(IPAddress.Loopback);
                                if (_RCMModel.IsConnected) _RCMModel.ConnectedToHardware(ref rtn);
                                Thread.Sleep(100);
                                IsRemoteControlOpend = _RCMModel.IsConnected;
                            }
                        }
                    });
                }
                catch (Exception ex)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "RemoteControl讀取錯誤", ex.Message, ""));
                }
                finally
                {
                    _IsRemoteControlPolling = false;
                }
            };
            _RemoteControlPollingTimer.Start();
        }

        private void InitializeDXFControls()
        {
            DxfTempFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "dxfTemps");
            if (!Directory.Exists(DxfTempFilePath)) Directory.CreateDirectory(DxfTempFilePath);

            DXFVM = new DxfCanvasUserControlModel();
            DXFVM.ControlWidth = _Config.DxfControlWidth;
            DXFVM.ControlHeight = _Config.DxfControlHeight;
            DXFVM.AllowSelectedListSize = _Config.DxfAllowSelectedListSize;
            DXFVM.DrawThick = _Config.DxfDrawThick;
            DXFVM.IsUseSupportLine = _Config.DxfIsUseSupportLine;
            DXFVM.IsUseSpotLight = true;
            DXFVM.CurrentMouseMode = MouseModeEnum.Disabled; //MouseModeEnum.Zoom;
            DXFVM.AllowSelectedListSize = 1;
            DXFVM.PropertyChanged += DXFVM_PropertyChanged;

            DXF_Count_Max = _Config.DxfCountMax;
        }

        private void InitializeLaserControls()
        {
            LaserSettingDatas = _DataBaseModule.ReloadLaserSettings();

            _LaserControlModule = new LaserControlModule(_Messenger);
            Task.Run(async () =>
            {
                var ok = await _LaserControlModule.ConnectAsync(); // 需在 LaserControlModel 加入 ConnectAsync
                if (!ok) _Messenger?.Send(new LogMessage(LogSource.SYS, "LaserControl", "Connect", "連線失敗"));
            });

            SaveParameterCommand = new RelayCommand(param =>
            {
                string flag = param as string;
                switch (flag)
                {
                    case "Laser.Setting":
                        _DataBaseModule.SyncLaserSettings(LaserSettingDatas);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "SaveParameterCommand", "Save", "LaserSettingDatas已同步到資料庫"));
                        break;
                    case "Laser.Measurement":
                        _DataBaseModule.SyncPWMeasurements(PWMeasurementDatas);
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "SaveParameterCommand", "Save", "PWMeasurementDatas已同步到資料庫"));
                        break;
                    case "Laser.MeasurementData":
                        break;
                }
            });

            SaveParameterAsCommand = new RelayCommand(param =>
            {
                string flag = param as string;
                switch (flag)
                {
                    case "Laser.Setting":
                        string copyName = SelectedLaserSettingItem.Name + "_Copy";
                        _DataBaseModule.CopyLaserSetting(SelectedLaserSettingItem.Name, copyName);
                        LaserSettingDatas = _DataBaseModule.ReloadLaserSettings();
                        var copySetting = LaserSettingDatas.FirstOrDefault(x => x.Name == copyName);
                        SelectedLaserSettingItem = copySetting;
                        if (null != copySetting)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "SaveParameterAsCommand", "Save As", $"已複製設定檔: {copySetting.Name}"));
                        }
                        else
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "SaveParameterAsCommand", "Save As", $"複製設定檔失敗: {copyName}"));
                        }
                        break;
                    case "Laser.Measurement":
                        {
                            break;
                        }
                    case "Laser.MeasurementData":
                        {
                            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                            {
                                Filter = "Text Files (*.pfc)|*.pfc|All Files (*.*)|*.*",
                                FileName = $"PFC_Measurement_{DateTime.Now:yyyyMMdd_HHmmss}.pfc",
                                InitialDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports")
                            };
                            if (saveFileDialog.ShowDialog() == true)
                            {
                                var sb = new StringBuilder();
                                foreach (var cell in PFCSeries.Points)
                                {
                                    sb.AppendLine($"{cell.X}\t{cell.Y}");
                                }
                                File.WriteAllText(saveFileDialog.FileName, sb.ToString(), Encoding.UTF8);
                                PFCFileList.Clear();
                                string supportDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports");
                                if (Directory.Exists(supportDir))
                                {
                                    var files = Directory.GetFiles(supportDir, "*.pfc");
                                    foreach (var file in files)
                                    {
                                        string fileName = Path.GetFileName(file);
                                        PFCFileList.Add(fileName);
                                    }
                                    if (PFCFileList.Count > 0)
                                    {
                                        SelectedPFCFileItem = PFCFileList.FirstOrDefault(x => x.Contains(saveFileDialog.SafeFileName));
                                        UpdateAllCharts(1);
                                    }
                                }
                            }
                            break;
                        }
                }
            });

            ApplyParameterCommand = new RelayCommand(param =>
            {
                string flag = param as string;
                switch (flag)
                {
                    case "Laser.Setting":
                        SelectedLaserSettingItem.AttnValue = LaserCurrentAttenuator;
                        SelectedLaserSettingItem.LaserEnergy = LaserCurrentEnergy;
                        return;
                }
            });

            if (_LaserControlPollingTimer != null)
            {
                _LaserControlPollingTimer.Stop();
                _LaserControlPollingTimer = null;
            }

            _LaserControlPollingTimer = new DispatcherTimer();
            _LaserControlPollingTimer.Interval = TimeSpan.FromMilliseconds(1100);
            _LaserControlPollingTimer.Tick += async (s, e) =>
            {
                if (_Disposed)
                    return;
                if (_IsLaserControlPolling) return; // 防止重疊執行
                _IsLaserControlPolling = true;

                try
                {
                    if (!_LaserControlModule.IsConnected) return;

                    var laser = CurrentLaser;
                    if (laser == null) return;

                    string key = _LaserPollKeys[_LaserPollIndex];
                    _LaserPollIndex = (_LaserPollIndex + 1) % _LaserPollKeys.Length;

                    using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                    {
                        var result = await laser.ReadAsync(key, cts.Token);
                        string value = result.Code == 0 ? (result.Value ?? "-") : "-";

                        // DispatcherTimer.Tick 在 UI Thread，可直接更新
                        switch (key)
                        {
                            case "State": RecipeManagePageVM.LaserState = value; break;
                            case "TK6SH2.1": RecipeManagePageVM.LaserTempTK6SH21 = value; break;
                            case "TK6SH3.1": RecipeManagePageVM.LaserTempTK6SH31 = value; break;
                            case "TK6SH3.2": RecipeManagePageVM.LaserTempTK6SH32 = value; break;
                            case "EnergyLevel": RecipeManagePageVM.LaserEnergyLevel = value; break;
                            case "InterlockStatus": RecipeManagePageVM.LaserInterlockStatus = value; break;
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // timeout，靜默略過，等下一輪
                }
                catch (Exception ex)
                {
                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "LaserControlPolling",
                        "輪詢錯誤",
                        ex.Message));
                }
                finally
                {
                    _IsLaserControlPolling = false;
                }
            };
        }

        private void InitializeBeamViewControls()
        {
            _Config.BeamViewFile.SetKeyValue("BeamView", "IsUse", "1");
            UseBeamView = true;
            BeamViewControlVM = new BeamViewUserControlModel(_Messenger);
            BeamViewControlVM.Initialize(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files"));
            BeamViewControlVM.StartBeamViewAutoConnect();
        }

        private void InitializeEnergyMaxControls()
        {
            _Config.EnergyMaxFile.SetKeyValue("EnergyMax", "IsUse", "1");
            _EnergyMaxModule = new EnergyMaxModule(_Messenger);
            _IsEnergyMaxInitializing = true;
            Task.Run(async () =>
            {
                await _EnergyMaxModule.ConnectAsync();
                _IsEnergyMaxInitializing = false;
            });
        }

        #endregion

        #region UI Initialization

        private void InitializeUiCollectionsAndCharts()
        {
            Mapping2D_ZoneList = new ObservableCollection<string>()
            {
                "Null",
                "Zone Camera - Stage",
                "Zone Laser - Camera"
            };
            Mapping2D_ZoneListSelectedIndex = 0;

            RecipeList = new ObservableCollection<string>();
            string recipesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes");
            if (Directory.Exists(recipesDir))
            {
                var files = Directory.GetFiles(recipesDir, "*.rcp");
                foreach (var file in files)
                    RecipeList.Add(Path.GetFileNameWithoutExtension(file));
            }
            SelectedRecipeItem = RecipeList.Count > 0 ? RecipeList[0] : string.Empty;

            PFCFileList.Clear();
            string supportDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports");
            if (Directory.Exists(supportDir))
            {
                var files = Directory.GetFiles(supportDir, "*.pfc");
                foreach (var file in files)
                    PFCFileList.Add(Path.GetFileName(file));
            }

            InitializePlotModels();
        }

        private void InitializePlotModels()
        {

            var xAxis1 = new OxyPlot.Axes.LinearAxis
            {
                Position = OxyPlot.Axes.AxisPosition.Bottom,
                Title = "Attenuator (%)",
                TitleColor = OxyColors.White,
                TextColor = OxyColors.White
            };
            var yAxis1 = new OxyPlot.Axes.LinearAxis
            {
                Position = OxyPlot.Axes.AxisPosition.Left,
                Title = "Energy (mJ)",
                TitleColor = OxyColors.White,
                TextColor = OxyColors.White
            };
            PFCPlotModel = new PlotModel()
            {
                Title = "PFC Data",
                TitleColor = OxyColors.White,
                TextColor = OxyColors.White
            };
            PFCPlotModel.Axes.Clear();
            PFCPlotModel.Axes.Add(xAxis1);
            PFCPlotModel.Axes.Add(yAxis1);

            PFCSeries = new LineSeries()
            {
                Title = "PFC Data",
                StrokeThickness = 1,
                Color = OxyColors.Red,
                MarkerType = MarkerType.Circle,
                MarkerSize = 3,
                MarkerFill = OxyColors.Green
            };
            PFCPlotModel.Series.Add(PFCSeries);

            var xAxis2 = new OxyPlot.Axes.LinearAxis
            {
                Position = OxyPlot.Axes.AxisPosition.Bottom,
                Title = "Attenuator (%)",
                TitleColor = OxyColors.White,
                TextColor = OxyColors.White
            };
            var yAxis2 = new OxyPlot.Axes.LinearAxis
            {
                Position = OxyPlot.Axes.AxisPosition.Left,
                Title = "Energy (mJ)",
                TitleColor = OxyColors.White,
                TextColor = OxyColors.White
            };
            PFCPlotModel_Home = new PlotModel()
            {
                Title = "PFC Data",
                TitleColor = OxyColors.White,
                TextColor = OxyColors.White
            };
            PFCPlotModel_Home.Axes.Clear();
            PFCPlotModel_Home.Axes.Add(xAxis2);
            PFCPlotModel_Home.Axes.Add(yAxis2);

            PFCSeries_Home = new LineSeries()
            {
                Title = "PFC Data",
                StrokeThickness = 1,
                Color = OxyColors.Red,
                MarkerType = MarkerType.Circle,
                MarkerSize = 3,
                MarkerFill = OxyColors.Green
            };
            PFCPlotModel_Home.Series.Add(PFCSeries_Home);

            if (PFCFileList.Count > 0)
            {
                SelectedPFCFileItem = PFCFileList.FirstOrDefault(x => x.Contains("532"));
                LoadLaserSettingPFC(_SelectedPFCFileItem, 2);
                UpdateAllCharts(0);
            }

            PointSensorPlotModel = new PlotModel { Title = "Point Sensor" };
            PointSensorPlotModel.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "X",      // X軸名稱
                Minimum = 0,      // X軸最小值
                Maximum = 100     // X軸最大值
            });

            PointSensorPlotModel.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Current Defocal (mm)", // Y軸名稱
                Minimum = 0,                    // Y軸最小值
                Maximum = 4000                  // Y軸最大值
            });
        }

        private void InitializeTimers()
        {
            if (_busySyncTimer != null)
            {
                _busySyncTimer.Stop();
                _busySyncTimer = null;
            }

            _busySyncTimer = new DispatcherTimer();
            _busySyncTimer.Interval = TimeSpan.FromMilliseconds(100);
            _busySyncTimer.Tick += (s, e) =>
            {
                if (_Disposed)
                    return;
                if (_FlowControl.IsBusy)
                {
                    IsBusy = true;
                    _LastBusyTimeStamp = DateTime.Now;
                }
                else if (IsBusy)
                {
                    if ((DateTime.Now - _LastBusyTimeStamp).TotalMilliseconds > 1000)
                    {
                        IsBusy = false;
                    }
                }
            };
            _busySyncTimer.Start();

            _CheckMachineStatusTimer = new DispatcherTimer();
            _CheckMachineStatusTimer.Interval = TimeSpan.FromMilliseconds(100);
            _CheckMachineStatusTimer.Tick += async (s, e) =>
            {
                if (!_Disposed)
                    await CheckStatusAsync();
            };
            _CheckMachineStatusTimer.Start();

            _taskTimer = new DispatcherTimer();
            _taskTimer.Interval = TimeSpan.FromMilliseconds(50);
            _taskTimer.Tick += (s, e) =>
            {
                if (_Disposed)
                    return;

                if (_taskStartTime.HasValue && _FlowControl.IsBusy)
                {
                    _taskElapsed = DateTime.Now - _taskStartTime.Value;
                    OnPropertyChanged(nameof(TaskElapsedTimeString));
                }
            };
        }

        #endregion

        #region FlowControl / Recipes

        private async Task StartFlowControlAsync()
        {
            if (_Disposed)
                throw new ObjectDisposedException(nameof(MainWindowViewModel));

            if (_FlowControl == null)
                throw new InvalidOperationException("FlowControl is null.");

            if (_FlowControl.IsRunning)
                return;

            if (_flowControlCts == null || _flowControlCts.IsCancellationRequested)
            {
                _flowControlCts?.Dispose();
                _flowControlCts = new CancellationTokenSource();
            }

            if (_flowControlStartTask != null && !_flowControlStartTask.IsCompleted)
                return;

            _flowControlStartTask = _FlowControl.StartAsync(FlowControlToken);

            await Task.Delay(100);

            if (_flowControlStartTask.IsFaulted)
            {
                throw _flowControlStartTask.Exception?.GetBaseException()
                      ?? new InvalidOperationException("FlowControl failed to start.");
            }

            if (_flowControlStartTask.IsCanceled)
            {
                throw new OperationCanceledException("FlowControl start task was canceled.");
            }

            _Messenger?.Send(new LogMessage(
                LogSource.SYS,
                "FlowControl",
                "StartAsync",
                "FlowControl 啟動完成"));
        }

        private async Task<bool> RunInitializeRecipeAsync()
        {
            try
            {
                var ctx = new RecipeRuntimeContext();
                ctx.Acs = _AcsControllerService;
                ctx.LaserProvider = () => CurrentLaser;
                ctx.EnergyMaxProvider = () => _EnergyMaxModule?.ControlVM?.EnergyMaxAdapter;
                ctx.BeamView = BeamViewControlVM?.BeamViewAdapter;
                ctx.AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0;
                ctx.AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1;
                ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort;
                ctx.IOControl = _IOControlModule?.IOService?.IOAdapt;

                var factory = new RecipeFactory();
                var xamlPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Files", "Recipes", "Initialize.xaml");

                if (!File.Exists(xamlPath))
                {
                    _InitializationAbortReason = "Initialize.xaml not found: " + xamlPath;

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "Initialize Recipe",
                        "File Not Found",
                        xamlPath));

                    return false;
                }

                var recipe = factory.LoadFromXaml(xamlPath);
                var errors = factory.Validate(recipe, ctx);
                if (errors != null && errors.Count > 0)
                {
                    _InitializationAbortReason = string.Join("\r\n", errors);

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "Initialize Recipe",
                        "Validate Error",
                        _InitializationAbortReason));

                    return false;
                }

                var compiledTasks = factory.Compile(recipe, ctx).ToList();
                if (compiledTasks.Count == 0)
                {
                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "Initialize Recipe",
                        "Skip",
                        "No tasks compiled."));
                    return true;
                }

                foreach (var task in compiledTasks)
                {
                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "Initialize Recipe",
                        "Compiled Task",
                        task.GetType().Name + " | " + task.Description));
                }

                foreach (var task in compiledTasks)
                    _FlowControl.AddTask(task);

                _Messenger?.Send(new LogMessage(
                    LogSource.SYS,
                    "Initialize Recipe",
                    "Enqueued",
                    "Initialize.xaml OK"));

                bool completed = await WaitInitializeRecipeFinishedAsync(
                    expectedTaskCount: compiledTasks.Count,
                    timeout: TimeSpan.FromMinutes(3))
                    .ConfigureAwait(false);

                if (!completed)
                {
                    _InitializationAbortReason = string.IsNullOrWhiteSpace(_InitializationAbortReason)
                        ? "Initialize recipe timeout or aborted."
                        : _InitializationAbortReason;

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "Initialize Recipe",
                        "Failed",
                        _InitializationAbortReason));

                    // D14：逾時或中止時清空排程器佇列，
                    // 避免殘留 Initialize Task 污染後續 AUTO RUN 製程。
                    _FlowControl.Stop();

                    return false;
                }

                _InitializationRecipeCompleted = true;

                _Messenger?.Send(new LogMessage(
                    LogSource.SYS,
                    "Initialize Recipe",
                    "Completed",
                    "Initialize.xaml finished successfully."));

                return true;
            }
            catch (Exception ex)
            {
                _InitializationAbortReason = ex.Message;

                _Messenger?.Send(new LogMessage(
                    LogSource.SYS,
                    "Initialize Recipe",
                    "Error",
                    ex.Message));

                return false;
            }
        }

        private async Task<bool> WaitInitializeRecipeFinishedAsync(int expectedTaskCount, TimeSpan timeout)
        {
            if (_FlowControl == null)
            {
                _InitializationAbortReason = "FlowControl is null.";
                return false;
            }

            var sw = Stopwatch.StartNew();
            int idleStableCount = 0;

            // D15：以獨立累計完成數判斷初始化完成。
            // FinishedTaskCount / QueueTaskCount 會在最後的 Flow Reset（或 Stop/Abort）被歸零，
            // 因此不能作為完成依據；改訂閱 TaskCompleted 事件累計到預期 Task 數。
            int completedCount = 0;
            Action<IDeviceTask> onTaskCompleted = _ => Interlocked.Increment(ref completedCount);
            _FlowControl.TaskCompleted += onTaskCompleted;

            try
            {
                while (sw.Elapsed < timeout)
                {
                    if (_Disposed)
                    {
                        _InitializationAbortReason = "ViewModel disposed during initialization.";
                        return false;
                    }

                    if (_FlowControlAbort || _FlowControlRunningAbort)
                    {
                        _InitializationAbortReason = "Initialization aborted by flow control.";
                        return false;
                    }

                    if (_FlowControl == null)
                    {
                        _InitializationAbortReason = "FlowControl is null.";
                        return false;
                    }

                    bool noPendingTasks = !_FlowControl.PendingTasks.Any();
                    bool idle = !_FlowControl.IsBusy;

                    bool completedByCount = Volatile.Read(ref completedCount) >= expectedTaskCount;

                    if (noPendingTasks && idle && completedByCount)
                    {
                        idleStableCount++;

                        // 避免剛 Dequeue、尚未 IsBusy=true 的短暫空窗誤判完成
                        if (idleStableCount >= 3)
                            return true;
                    }
                    else
                    {
                        idleStableCount = 0;
                    }

                    await Task.Delay(1000).ConfigureAwait(false);
                }

                _InitializationAbortReason = "WaitInitializeRecipeFinishedAsync timeout.";
                return false;
            }
            finally
            {
                if (_FlowControl != null)
                    _FlowControl.TaskCompleted -= onTaskCompleted;
            }
        }

        public void FlowControl_Insert_AutoRun()
        {
            _Messenger?.Send(new LogMessage(LogSource.UI, "自動流程", "Start", "進行自動流程"));
            Model.RecipeTrace.Write("AUTORUN_PRESS", $"ParaFile={RecipeManagePageVM.LastRecipePath}");
            DXFVM.IsUseSpotLight = true;
            DXFVM.Scale = 1;
            DXFVM.ZoomToScale(1);

            StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
            StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
            StatusAlertWindowVM.ButtonType = 1;
            StatusAlertWindowVM.AlertMessage = $"即將開始自動流程，按下OK後繼續，依序檢查製程與設備狀態";
            {
                var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                alertWindow.Owner = Application.Current.MainWindow; ;
                alertWindow.ShowDialog();
                if (!StatusAlertWindowVM.IsOKPressed)
                {
                    Model.RecipeTrace.Write("AUTORUN_CANCEL", "使用者未按 OK");
                    return;
                }
            }

            #region Set Parameters

            _FlowControlAbort = false;
            _FlowControlRunningAbort = false;
            if (EnabledRecipeManagers.Count <= 0)
            {
                Model.RecipeTrace.Write("AUTORUN_CANCEL", RecipeManagerList.Count > 0 ? "所有加工行均已停用" : "製程未選取");
                StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                StatusAlertWindowVM.ButtonType = 0;
                StatusAlertWindowVM.AlertMessage = RecipeManagerList.Count > 0 ? "所有加工行均已停用，請至少啟用一行" : $"製程未選取，請選擇製程";
                var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                alertWindow.Owner = Application.Current.MainWindow; ;
                alertWindow.ShowDialog();
                return;
            }

            var laserService = CurrentLaser;
            var laserSetting = SelectedLaserSettingItem?.Clone();
            var delayValue = RecipeManagePageVM.RP_Delay_Value;
            var isUseLaser = RecipeManagePageVM.IsUseLaser;
            var burstCount = laserSetting.LaserBurstCount;
            var laserDelayAfterTrigger = 1.0 * 1000 / laserSetting.LaserRepetitionRate;
            _Messenger?.Send(new LogMessage(LogSource.SYS, "自動流程", $"Parameter", $"Burst單發間隔 : {laserDelayAfterTrigger}"));
            var laserDelayAfterTriggerBurstCount = (burstCount + 1) * 1000 / laserSetting.LaserRepetitionRate;// + 50;
            if (burstCount > 1)
                _Messenger?.Send(new LogMessage(LogSource.SYS, "自動流程", "Parameter", $"Burst {burstCount} 發間隔: {laserDelayAfterTriggerBurstCount}"));
            var isUseMotion = true;
            var isUseBeamView = false;
            var isUseEnergyMax = false;
            var motionPositionsSnapshot = MotionPositionsDatas.Select(x => x.Clone()).ToList();
            var motion_T1_Position_P1 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P1")?.Position_t1 ?? 0.0;
            var motion_T1_Position_P0 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P0")?.Position_t1 ?? 0.0;
            var motion_XY_LaserOffset = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
            var currentVelX = MotionDashboardViewModel.AxisDatas.FirstOrDefault(x => x.AxisNo == AxisX).Velocity;
            var currentVelY = MotionDashboardViewModel.AxisDatas.FirstOrDefault(x => x.AxisNo == AxisY).Velocity;
            double velX = Math.Abs(RecipeManagePageVM.RP_PitchX_Value) / laserDelayAfterTriggerBurstCount * 1000;
            double velY = Math.Abs(RecipeManagePageVM.RP_PitchY_Value) / laserDelayAfterTriggerBurstCount * 1000;

            #endregion

            _Messenger?.Send(new LogMessage(LogSource.SYS, "自動流程", "Device", "確認設備連線狀態"));

            #region Check Device Status

            if (!CheckDeviceConnections(isUseMotion, isUseLaser, isUseBeamView, isUseEnergyMax, out string errorMsg))
            {
                StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                StatusAlertWindowVM.ButtonType = 1;
                StatusAlertWindowVM.AlertMessage = $"{errorMsg}，請確認設備狀態或按下OK繼續";
                var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                alertWindow.Owner = Application.Current.MainWindow; ;
                alertWindow.ShowDialog();
                if (!StatusAlertWindowVM.IsOKPressed)
                {
                    Model.RecipeTrace.Write("AUTORUN_CANCEL", $"設備檢查後使用者未按 OK：{errorMsg}");
                    return;
                }
            }
            MotionDashboardViewModel.SetAxisDataAsDefault();
            MotionDashboardViewModel.AxesEnabledCommand.Execute(null);
            DXFVM.IsUseSpotLight = true;

            #endregion

            // 清空 FlowControl 任務 ---
            FlowControlHistory.Clear();

            Func<Recipes.PathSource, IList<Recipes.XY>> pathProvider = (src) =>
            {
                var pts = new List<Recipes.XY>();
                if (src == Recipes.PathSource.RecipeManagerList)
                {
                    foreach (var cell in EnabledRecipeManagers)
                    {

                        int idx = 0;
                        foreach (var seg in cell.RecipeDxfPathInfos)
                            foreach (var v in seg.Vertices)
                            {
                                double x = v.X + (motion_XY_LaserOffset != null ? motion_XY_LaserOffset.Position_x : 0);
                                double y = v.Y + (motion_XY_LaserOffset != null ? motion_XY_LaserOffset.Position_y : 0);

                                double? attn = null;
                                if (cell.Attenuators != null && idx < cell.Attenuators.Count)
                                    attn = cell.Attenuators[idx];

                                int? burstLength = null;
                                if (cell.BurstCounts != null && idx < cell.BurstCounts.Count)
                                    burstLength = cell.BurstCounts[idx];

                                pts.Add(new Recipes.XY(x, y) { Attenuator = attn, BurstCount = burstLength });
                                idx++;
                            }
                    }
                }
                return pts;
            };

            // 建立 runtime context
            var ctx = new RecipeRuntimeContext();
            ctx.Acs = _AcsControllerService;
            ctx.LaserProvider = () => CurrentLaser;
            ctx.EnergyMaxProvider = () => _EnergyMaxModule?.ControlVM?.EnergyMaxAdapter;
            ctx.BeamView = BeamViewControlVM.BeamViewAdapter;
            ctx.AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0;
            ctx.AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1;
            ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort;
            ctx.PathProvider = pathProvider;

            // Load XAML + Validate + Compile + Enqueue
            var recipeFactory = new RecipeFactory();
            var xamlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes", "AutoRun.xaml");
            var recipe = recipeFactory.LoadFromXaml(xamlPath);

            var errors = recipeFactory.Validate(recipe, ctx);
            if (errors != null && errors.Count > 0)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS,
                    "Initialize Recipe", "Validate Error",
                    string.Join("\r\n", errors)));
                Model.RecipeTrace.Write("AUTORUN_CANCEL", $"Validate Error：{string.Join("; ", errors)}");
                return;
            }

            string traceSummary = BuildAutoRunTraceSummary(xamlPath, laserSetting, isUseLaser, delayValue);
            var compiledTasks = recipeFactory.Compile(recipe, ctx).ToList();

            // 結束記錄排在最後的 FlowStep Stop 之前，避免 Reset 後多出一個任務
            int stopIndex = compiledTasks.FindLastIndex(t => t is FlowTask ft && ft.Action == FlowControlTaskCommand.Stop);
            var shutdownTasks = BuildLaserShutdownTasks(laserSetting?.WaveLength ?? "532nm", delayValue, "AutoRun Finish, Laser Off").ToList();
            if (stopIndex >= 0) compiledTasks.InsertRange(stopIndex, shutdownTasks);
            else compiledTasks.AddRange(shutdownTasks);

            var endTrace = new ActionTask(() => Model.RecipeTrace.Write("AUTORUN_END", "Completed"), "RecipeTrace AutoRun End");
            stopIndex = compiledTasks.FindLastIndex(t => t is FlowTask ft && ft.Action == FlowControlTaskCommand.Stop);
            if (stopIndex >= 0) compiledTasks.Insert(stopIndex, endTrace);
            else compiledTasks.Add(endTrace);

            _FlowControl.AddTask(new ActionTask(() => Model.RecipeTrace.Write("AUTORUN_START", traceSummary), "RecipeTrace AutoRun Start"));
            foreach (var task in compiledTasks)
                _FlowControl.AddTask(task);
        }

        private string BuildAutoRunTraceSummary(string scriptPath, LaserSettingModel laserSetting, bool isUseLaser, double delayValue)
        {
            var sb = new StringBuilder();
            sb.Append($"ParaFile={RecipeManagePageVM.LastRecipePath}; Script={scriptPath}");
            sb.Append($"; PitchX={RecipeManagePageVM.RP_PitchX_Value}; PitchY={RecipeManagePageVM.RP_PitchY_Value}");
            sb.Append($"; Diameter={RecipeManagePageVM.RP_Diameter_Value}; Delay={delayValue}; UseLaser={isUseLaser}");
            if (laserSetting != null)
            {
                sb.Append($"; Laser={laserSetting.Name}, WaveLength={laserSetting.WaveLength}, Energy={laserSetting.LaserEnergy}, Rate={laserSetting.LaserRepetitionRate}, Burst={laserSetting.LaserBurstCount}");
            }
            sb.Append($"; Cells=啟用 {EnabledRecipeManagers.Count} / 共 {RecipeManagerList.Count}");
            foreach (var cell in EnabledRecipeManagers)
            {
                int vertexCount = cell.RecipeDxfPathInfos.Sum(seg => seg.Vertices.Count);
                sb.Append($" [#{cell.Index} Rcp={cell.RecipeName}, Control={cell.LaserControl}, Chuck=({cell.ChuckOffsetX},{cell.ChuckOffsetY}), Segments={cell.RecipeDxfPathInfos.Count}, Vertices={vertexCount}]");
            }
            return sb.ToString();
        }

        public void FlowControl_Insert_BeamView()
        {
            _Messenger?.Send(new LogMessage(LogSource.UI, "自動流程", "Start", "進行BeamView測試流程"));

            StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
            StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
            StatusAlertWindowVM.ButtonType = 1;
            StatusAlertWindowVM.AlertMessage = $"即將開始BeamView流程，按下OK後繼續，依序檢查參數與設備狀態";
            {
                var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                alertWindow.Owner = Application.Current.MainWindow; ;
                alertWindow.ShowDialog();
                if (!StatusAlertWindowVM.IsOKPressed)
                {
                    return;
                }
            }

            #region Set Parameters

            _FlowControlAbort = false;
            _FlowControlRunningAbort = false;

            var laserService = CurrentLaser;
            var laserSetting = SelectedLaserSettingItem?.Clone();
            var delayValue = RecipeManagePageVM.RP_Delay_Value;
            delayValue = delayValue == 0 ? 1000 : delayValue;
            var isUseMotion = true;
            var isUseLaser = true;
            var isUseBeamView = true;
            var isUseEnergyMax = false;
            var isMoveToP0AfterFlow = true;
            var motionPositionsSnapshot = MotionPositionsDatas.Select(x => x.Clone()).ToList();
            var motion_T1_Position_P0 = motionPositionsSnapshot.FirstOrDefault(x => x.Name == "T1_Pos_P0")?.Position_t1 ?? 0.0;

            #endregion

            #region Check Device Status

            if (!CheckDeviceConnections(isUseMotion, isUseLaser, isUseBeamView, isUseEnergyMax, out string errorMsg))
            {
                StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                StatusAlertWindowVM.ButtonType = 1;
                StatusAlertWindowVM.AlertMessage = $"{errorMsg}，請確認設備狀態或按下OK繼續";
                var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                alertWindow.Owner = Application.Current.MainWindow; ;
                alertWindow.ShowDialog();
                if (!StatusAlertWindowVM.IsOKPressed)
                {
                    return;
                }
            }
            MotionDashboardViewModel.SetAxisDataAsDefault();
            MotionDashboardViewModel.AxesEnabledCommand.Execute(null);
            DXFVM.IsUseSpotLight = true;

            #endregion

            // 清空 FlowControl 任務 ---
            FlowControlHistory.Clear();

            // 建立 runtime context
            var ctx = new RecipeRuntimeContext();
            ctx.Acs = _AcsControllerService;
            ctx.LaserProvider = () => CurrentLaser;
            ctx.EnergyMaxProvider = () => _EnergyMaxModule?.ControlVM?.EnergyMaxAdapter;
            ctx.BeamView = BeamViewControlVM.BeamViewAdapter;
            ctx.AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0;
            ctx.AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1;
            ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort;

            // Load XAML + Validate + Compile + Enqueue
            var recipeFactory = new RecipeFactory();
            var xamlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes", "BeamView.xaml");
            var recipe = recipeFactory.LoadFromXaml(xamlPath);

            var errors = recipeFactory.Validate(recipe, ctx);
            if (errors != null && errors.Count > 0)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS,
                    "Initialize Recipe", "Validate Error",
                    string.Join("\r\n", errors)));
                return;
            }

            foreach (var task in recipeFactory.Compile(recipe, ctx))
            {
                if (task is FlowTask)
                {
                    if (task.Description == "Flow Stop")
                    {
                        if (isMoveToP0AfterFlow)
                        {
                            _FlowControl.AddTask(new AcsMoveTask(
                                _AcsControllerService,
                                AxisT1, ACS.SPiiPlusNET.Axis.ACSC_NONE,
                                MotionTaskCommand.MoveTo_Position,
                                motion_T1_Position_P0, 0.0,
                                true, "", default, TimeSpan.FromMilliseconds(20000), default));
                        }
                    }
                }
                _FlowControl.AddTask(task);
            }
        }

        private IEnumerable<IDeviceTask> BuildLaserShutdownTasks(string waveLength, int delayValue, string description)
        {
            var laserProvider = CurrentLaser;
            if (laserProvider == null) yield break;
            yield return new LaserTask(laserProvider, LaserTaskCommand.Energy, "SetEnergyLevel", "OFF", 0, $"{description}", delayValue);
            yield return new LaserTask(laserProvider, LaserTaskCommand.PGConfig, "SetPGConfig", waveLength, 0, $"{description} change wavelength : {waveLength}", delayValue);
            yield return new LaserTask(laserProvider, LaserTaskCommand.Attenuator, $"SetAttnValue{waveLength}", waveLength, 0, $"{description} set AttnValue to 0", delayValue);
            yield return new LaserTask(laserProvider, LaserTaskCommand.Stop, "Stop", "", 0, $"{description} Stop", delayValue);
        }

        private void AddLaserShutdownTask(string waveLength = "532nm", int delayValue = 1000, string description = "Laser OFF")
        {
            foreach (var task in BuildLaserShutdownTasks(waveLength, delayValue, description))
                _FlowControl.AddTask(task);
        }

        private void AddMoveToPositionTasks(double targetX, double targetY, bool isWaitUntilAxisStop, int moveDelay, int extraDelay)
        {
            _FlowControl.AddTask(new AcsMoveTask(
                _AcsControllerService,
                AxisX, AxisY,
                MotionTaskCommand.MoveTo_Position_Axes,
                targetX, targetY,
                isWaitUntilAxisStop, "", default, TimeSpan.FromMilliseconds(moveDelay), TimeSpan.FromMilliseconds(extraDelay)));
        }

        private bool CheckDeviceConnections(bool bMotion, bool bLaser, bool bBeamView, bool bEnergyMax, out string errorMsg)
        {
            var errors = new List<string>();
            if (bMotion && !MotionDashboardViewModel.IsConnected) errors.Add("ACS未連線");
            if (bLaser && !_LaserControlModule.IsConnected) errors.Add("Laser未連線");
            if (bBeamView && !BeamViewControlVM.IsConnected) errors.Add("BeamView未連線");
            if (bEnergyMax && !_EnergyMaxModule.IsConnected) errors.Add("EnergyMax未連線");
            errorMsg = string.Join("、", errors);
            return errors.Count == 0;
        }

        #endregion

        #region Navigation

        private void SelectPageType(PageEnum pageEnum)
        {
            //DXFVM.IsUseSpotLight = false;
            switch (pageEnum)
            {
                case PageEnum.User:
                    var loginWindowView = new LoginWindowView(LoginWindowVM);
                    loginWindowView.Owner = Application.Current.MainWindow;
                    loginWindowView.ShowDialog();
                    LoginWindowVM.IsLoginPanelVisible = true;
                    break;
                case PageEnum.Recipe:
                    TabMainSelectedIndex = 0;
                    RecipeManagePageVM.RP_PositionX_Value = MotionPosition_LaserOffset.Position_x;
                    RecipeManagePageVM.RP_PositionY_Value = MotionPosition_LaserOffset.Position_y;
                    break;
                case PageEnum.Home:
                    TabMainSelectedIndex = 1;
                    DXFVM.ResetView();
                    // 製程進行中(Start~Stop)切回 HOME:依目前 Stage 位置恢復綠點,不影響製程
                    if (_taskTimer != null && _taskTimer.IsEnabled)
                    {
                        SyncSpotLightToStage();
                        DXFVM.IsUseSpotLight = true;
                    }
                    else
                    {
                        DXFVM.IsUseSpotLight = false;
                    }
                    OnPropertyChanged(nameof(RecipeFileName));
                    BeamViewControlVM?.RefreshProfileCommand.Execute(null);
                    break;
                case PageEnum.Engineer:
                    TabMainSelectedIndex = 2;
                    break;
                case PageEnum.Canvas:
                    TabMainSelectedIndex = 3;
                    //DXFVM.IsUseSpotLight = true;
                    break;
                case PageEnum.Manual:
                    TabMainSelectedIndex = 4;
                    break;
                case PageEnum.Analysis:
                    TabMainSelectedIndex = 5;
                    break;
                case PageEnum.Log:
                    TabMainSelectedIndex = 6;
                    break;
                case PageEnum.Errors:
                    //TabMainSelectedIndex = 7;
                    var errorCodeAlertWindow = new ErrorCodeAlertWindow(_Messenger, ErrorCodeAlertWindowVM);
                    errorCodeAlertWindow.Owner = Application.Current.MainWindow; ;
                    errorCodeAlertWindow.ShowDialog();
                    break;
                case PageEnum.Status:
                    TabMainSelectedIndex = 8;
                    break;
                case PageEnum.Process:
                    var recipeView = new RecipeEditorView(RecipeEditorVM);
                    recipeView.Owner = Application.Current.MainWindow;
                    recipeView.ShowDialog();
                    break;
                case PageEnum.DataBase:
                    var newDBWindowVM = new DataBaseWindowViewModel(_Messenger);
                    newDBWindowVM.AccountDatas = new ObservableCollection<AccountModel>(AccountDatas);
                    newDBWindowVM.AuthorityByUserLevelDatas = new ObservableCollection<AuthorityByUserLevelModel>(AuthorityByUserLevelDatas);
                    newDBWindowVM.LCIGalvoControlDatas = new ObservableCollection<LCIGalvoControlModel>(LCIGalvoControlDatas);
                    newDBWindowVM.LaserSettingDatas = new ObservableCollection<LaserSettingModel>(LaserSettingDatas);
                    newDBWindowVM.PWMeasurementDatas = new ObservableCollection<PWMeasurementModel>(PWMeasurementDatas);
                    newDBWindowVM.DioSettingDatas = new ObservableCollection<DioSettingModel>(DioSettingDatas);
                    newDBWindowVM.ErrorListDatas = new ObservableCollection<ErrorListModel>(ErrorListDatas);
                    newDBWindowVM.GaugeLimitDatas = new ObservableCollection<GaugeLimitModel>(GaugeLimitDatas);
                    newDBWindowVM.MotionPositionsDatas = new ObservableCollection<MotionPositionsModel>(MotionPositionsDatas);
                    newDBWindowVM.MotionSettingDatas = new ObservableCollection<MotionSettingModel>(MotionSettingDatas);
                    newDBWindowVM.RecipeListDatas = new ObservableCollection<RecipeListModel>(RecipeListDatas);
                    newDBWindowVM.StatisticsDatas = new ObservableCollection<StatisticsModel>(StatisticsDatas);

                    var newDBWindow = new DataBaseWindow(_Messenger, newDBWindowVM);
                    if (newDBWindow.ShowDialog().Value)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.UI, "DataBaseWindow", "Show", "OK"));
                    }
                    else
                    {
                        _Messenger?.Send(new LogMessage(LogSource.UI, "DataBaseWindow", "Show", "Close"));
                    }
                    SelectPageTypeCommand.Execute(PageEnum.Home);
                    break;
                case PageEnum.Exit:
                    AddLaserShutdownTask(SelectedLaserSettingItem?.Clone().WaveLength, 1000, "Exit, Laser Off");
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
                    SaveLogFileCommand.Execute(null);
                    this.Dispose();
                    Application.Current.Shutdown();
                    break;
            }
        }

        private void SelectEngPageType(EngSubPageEnum pageEnum)
        {
            switch (pageEnum)
            {
                case EngSubPageEnum.MotionController:
                    TabEngSelectedIndex = 0;
                    break;
                case EngSubPageEnum.Vision:
                    TabEngSelectedIndex = 1;
                    break;
                case EngSubPageEnum.Laser:
                    TabEngSelectedIndex = 2;
                    break;
                case EngSubPageEnum.PointSensor:
                    TabEngSelectedIndex = 3;
                    break;
                case EngSubPageEnum.LCIGalvo:
                    TabEngSelectedIndex = 4;
                    break;
                case EngSubPageEnum.DIO:
                    TabEngSelectedIndex = 5;
                    break;
                case EngSubPageEnum.Mappting2D:
                    TabEngSelectedIndex = 6;
                    break;
                case EngSubPageEnum.System:
                    TabEngSelectedIndex = 7;
                    break;
                case EngSubPageEnum.SuperbCON2:
                    TabEngSelectedIndex = 8;
                    break;
                case EngSubPageEnum.BeamView:
                    TabEngSelectedIndex = 9;
                    break;
                case EngSubPageEnum.EnergyMax:
                    TabEngSelectedIndex = 10;
                    break;
            }
        }

        private void UpdateCurrentEngSubPageViewModel()
        {
            switch (SelectedEngSubPage)
            {
                case EngSubPageEnum.MotionController:
                    CurrentEngSubPageViewModel = MotionDashboardViewModel;
                    break;
                case EngSubPageEnum.Vision:
                    CurrentEngSubPageViewModel = VisionControlVM;
                    break;
                case EngSubPageEnum.Laser:
                    CurrentEngSubPageViewModel = _LaserControlModule?.ControlVM;
                    break;
                case EngSubPageEnum.BeamView:
                    CurrentEngSubPageViewModel = BeamViewControlVM;
                    break;
                // 其他子頁面...
                default:
                    CurrentEngSubPageViewModel = null;
                    break;
            }
        }

        #endregion

        #region Event Handlers - PropertyChanged

        private void RecipeManagePageVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "DXFVM")
            {
                DXFVM.AllParsedModels = RecipeManagePageVM.DXFVM.AllParsedModels;
                DXFVM.UpdateDisplay(true, true);
                //DXFVM.Scale = 1.0;
                SelectedDXFControl = DXFVM;
                DXFSegmentsListItems = new ObservableCollection<DxfPathInfo>(DXFVM.AllParsedModels.SelectMany(m => m.Paths));
                var hasGalvo = LaserSettingDatas.Any(x => x.Name.Contains("Galvo"));
                var hasFixedBeam = LaserSettingDatas.Any(x => x.Name.Contains("FixedBeam"));
                foreach (var cell in DXFSegmentsListItems)
                {
                    if (hasGalvo && hasFixedBeam)
                    {
                        if (cell.Bounds.Width <= 40 && cell.Bounds.Height < 40)
                        {
                            cell.ControlParameter = "Galvo";
                            cell.LaserParameter = SelectedLaserSettingItem.Name;
                        }
                        else
                        {
                            cell.ControlParameter = "FixedBeam";
                            cell.LaserParameter = SelectedLaserSettingItem.Name;
                        }
                    }
                    else if (hasGalvo)
                    {
                        cell.ControlParameter = "Galvo";
                        cell.LaserParameter = SelectedLaserSettingItem.Name;
                    }
                    else if (hasFixedBeam)
                    {
                        cell.ControlParameter = "FixedBeam";
                        cell.LaserParameter = SelectedLaserSettingItem.Name;
                    }
                    else
                    {
                        cell.ControlParameter = SelectedLaserSettingItem.WaveLength;
                        cell.LaserParameter = SelectedLaserSettingItem.Name;
                    }
                    cell.LayerName = $"{cell.ControlParameter}_{cell.LaserParameter}";
                }

                RecipeManagerList.Clear();
                OnDxfCanvasesUpdated?.Invoke("Clear");

                var tempRecipeManager = new RecipeManager()
                {
                    Index = RecipeManagerList.Count,
                    ChuckOffsetX = 100,//AddtoChuckOffsetX
                    ChuckOffsetY = 100,//AddtoChuckOffsetY
                    LaserControl = LaserControlType.FixedBeam,
                    LaserSettingName = SelectedLaserSettingItem,
                    RecipeName = SelectedRecipeItem,
                    RecipeDxfPathInfos = _DXFSegmentsListItems,
                    Attenuators = RecipeManagePageVM.LastSnakeAttenuators ?? new List<double>()
                };

                RecipeManagerList.Add(tempRecipeManager);
                OnDxfCanvasesUpdated?.Invoke("Add");
                //DXFVM.ResetView();
            }
            if (e.PropertyName == nameof(RecipeManagePageVM.GeneratedRecipeManagers))
            {
                RecipeManagerList.Clear();
                foreach (var rm in RecipeManagePageVM.GeneratedRecipeManagers)
                    RecipeManagerList.Add(rm);

                // 如果你 UI 還需要 DXFSegmentsListItems（列表顯示），可以展平
                DXFSegmentsListItems = new ObservableCollection<DxfPathInfo>(
                    RecipeManagerList.SelectMany(rm => rm.RecipeDxfPathInfos));
                //DXFVM.ResetView();
                return;
            }
        }

        private void VisionControlVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case "IsConnected":
                    // 連線狀態改變時的處理
                    if (VisionControlVM.IsConnected)
                    {
                        VisionControlVM.FocusRect = new Rect((VisionControlVM.ImageWidth - 50) / 2, (VisionControlVM.ImageHeight - 50) / 2, 50, 50);
                        //VisionControlVM.Grab();
                        VisionControlVM.StartAcquisition();
                        //AlertTowerUserControlModel.StateCode = 1;
                    }
                    else
                    {
                        Task.Run(() =>
                        {
                            //_IOControlModule.IOService.WriteDOBit(0, 0, 1); // RedLight
                            //AlertTowerUserControlModel.StateCode = 4;
                        });
                    }
                    break;
                case "Sharpness":
                    VisionSharpness = Math.Round(VisionControlVM.Sharpness, 3);
                    break;
                case "MousePositionX":
                    VisionMouseX = VisionControlVM.MousePositionX;
                    break;
                case "MousePositionY":
                    VisionMouseY = VisionControlVM.MousePositionY;
                    break;
            }
        }

        private void RealSenseControlVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case "IsConnected":
                    // 連線狀態改變時的處理
                    if (RealSenseControlVM.IsConnected)
                    {
                        RealSenseControlVM.StartAcquisition();
                    }
                    else
                    {
                        RealSenseControlVM.StopAcquisition();
                    }
                    break;
            }
        }

        private void DXFVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            OnPropertyChanged(e.PropertyName);
        }

        #endregion

        #region Event Handlers - Messenger

        private void HandleVisionTaskCommandMessage(object recipient, VisionTaskCommandMessage message)
        {
            switch (message.Instruction)
            {
                case VisionTaskCommand.Snap:
                    if (VisionControlVM.IsAcquiring)
                    {
                        VisionControlVM.StopAcquisition();
                    }
                    VisionControlVM.Grab();
                    break;
                case VisionTaskCommand.StartAcquisition:
                    if (!VisionControlVM.IsAcquiring)
                    {
                        VisionControlVM.StartAcquisition();
                    }
                    break;
                case VisionTaskCommand.StopAcquisition:
                    if (VisionControlVM.IsAcquiring)
                    {
                        VisionControlVM.StopAcquisition();
                    }
                    break;
                case VisionTaskCommand.SaveImage:
                    VisionControlVM.SaveImage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"Image-{DateTime.Now.ToString("yyyy-MM-dd hhmmss")}.png"));
                    break;
            }
        }

        private void HandleLightControlTaskCommandMessage(object recipient, LightControlTaskCommandMessage message)
        {
            switch (message.Instruction)
            {
                case LightControlTaskCommand.SetIntensity:
                    if (null != OPTLightControlModel && OPTLightControlModel.IsConnected)
                    {
                        var channel = message.Parameters.ContainsKey("Channel") ? int.Parse(message.Parameters["Channel"]) : 0;
                        var value = message.Parameters.ContainsKey("Value") ? int.Parse(message.Parameters["Value"]) : 0;
                        if (channel >= 1 && channel <= LighControlChannelCount)
                        {
                            OPTLightControlModel.SetLight(channel, Clamp(value, 0, 255));
                        }
                    }
                    break;
                case LightControlTaskCommand.TurnOnOffChannel:
                    if (null != OPTLightControlModel && OPTLightControlModel.IsConnected)
                    {
                        var channel = message.Parameters.ContainsKey("Channel") ? int.Parse(message.Parameters["Channel"]) : 0;
                        var value = message.Parameters.ContainsKey("Value") ? int.Parse(message.Parameters["Value"]) > 0 : false;
                        if (channel >= 1 && channel <= LighControlChannelCount)
                        {
                            OPTLightControlModel.TurnLight(channel, value);
                        }
                    }
                    break;
            }
        }

        private void HandleRemoteControlTaskCommandMessage(object recipient, RemoteControlTaskCommandMessage message)
        {
            switch (message.Instruction)
            {
                case RemoteControlRecipeTaskAction.Run:
                    var isSuccess = message.Parameters.ContainsKey("IsSuccess") ? bool.Parse(message.Parameters["IsSuccess"]) : false;
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "RemoteControl", "Run", isSuccess ? "OK" : "Fail"));
                    break;
            }
        }

        private void HandleRealSenseUserControlMessage(object recipient, RealSenseUserControlMessage message)
        {
            switch (message.ControlEnum)
            {
                case RealSenseUserControlEnum.PressUp:
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "RealSense", "Mouece Up", $"({message.X},{message.Y})"));
                    break;
                case RealSenseUserControlEnum.PressDown:
                    break;
            }
        }

        private void HandleLogMessage(object recipient, LogMessage message)
        {
            string[] sp;
            switch (message.LogEntry.ClassName)
            {
                case "ErrorCodeAlertWindowViewModel":
                    {
                        switch (message.LogEntry.Content)
                        {
                            case "SetIO":
                                {
                                    sp = message.LogEntry.Detail.Split(':');
                                    if (sp.Length == 2)
                                    {
                                        var dio = DOPorts.FirstOrDefault(d => d.Name == "三色燈BZ");
                                        if (null != dio)
                                        {
                                            dio.Value = sp[1] == "True";
                                        }
                                    }
                                }
                                break;
                            case "SetAxes":
                                {
                                    if (MotionDashboardViewModel == null)
                                    {
                                        _Messenger?.Send(new LogMessage(LogSource.SYS, "Axis Home", "Skipped", "Motion 未初始化，略過 HOME / Enable Axes"));
                                        break;
                                    }

                                    if (message.LogEntry.Detail == "HOME")
                                    {
                                        DateTime tStart = DateTime.Now;
                                        if (MotionDashboardViewModel.MotorHomeAxisXBuffer != ACS.SPiiPlusNET.ProgramBuffer.ACSC_NONE)
                                        {
                                            _FlowControl.AddTask(new AcsRunBufferTask(
                                                _AcsControllerService,
                                                MotionDashboardViewModel.MotorHomeAxisXBuffer,
                                                default, default, default, default));
                                            //MotionDashboardViewModel.AxisHomeCommand.Execute("AxisX");
                                        }
                                        if (MotionDashboardViewModel.MotorHomeAxisYBuffer != ACS.SPiiPlusNET.ProgramBuffer.ACSC_NONE)
                                        {
                                            _FlowControl.AddTask(new AcsRunBufferTask(
                                                _AcsControllerService,
                                                MotionDashboardViewModel.MotorHomeAxisYBuffer,
                                                default, default, default, default));
                                            //MotionDashboardViewModel.AxisHomeCommand.Execute("AxisY");
                                        }
                                        if (MotionDashboardViewModel.MotorHomeAxisZBuffer != ACS.SPiiPlusNET.ProgramBuffer.ACSC_NONE)
                                        {
                                            _FlowControl.AddTask(new AcsRunBufferTask(
                                                _AcsControllerService,
                                                MotionDashboardViewModel.MotorHomeAxisZBuffer,
                                                default, default, default, default));
                                            //MotionDashboardViewModel.AxisHomeCommand.Execute("AxisZ");
                                        }
                                        _FlowControl.AddTask(new AcsMoveTask(
                                            _AcsControllerService,
                                            AxisX, AxisY,
                                            MotionTaskCommand.Wait_Until_Position,
                                            0.0, 0.0,
                                            true, "", default, TimeSpan.FromMilliseconds(1000), default));
                                        _Messenger?.Send(new LogMessage(LogSource.SYS, "Axis Home", "Checked", $""));
                                    }
                                    else if (message.LogEntry.Detail == "Enable Axes")
                                    {
                                        MotionDashboardViewModel.AxesEnabledCommand.Execute(null);
                                    }
                                }
                                break;
                        }
                        break;
                    }
                default:
                    {
                        switch (message.LogEntry.SimpleContent)
                        {
                            case "FlowControl":
                                {
                                    switch (message.LogEntry.Content)
                                    {
                                        case "AddTask":
                                            FlowControlHistory.Add(message.LogEntry.Detail);
                                            break;
                                    }
                                    break;
                                }
                            default:
                                {
                                    Debug.WriteLine($"HandleLogMessage:{message.LogEntry.Detail}");
                                    break;
                                }
                        }
                        break;
                    }
            }
        }

        private void HandleStatusAlertMessage(object recipient, StatusAlertMessage message)
        {
            switch (message.Command)
            {
                case LaserTaskCommand.Fire:
                    if (_LaserControlModule.AttenuationValue < 0 || _LaserControlModule.AttenuationValue > 100)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "LaserTaskCommand Fire", "Attenuator", $"Attenuator is not between [0 - 100]"));
                        return;
                    }
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Energy, "Level", "OFF", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.PGConfig, "532nm", "", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Attenuator, "532nm", "", _LaserControlModule.AttenuationValue, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Burst, "Mode", "Continuous", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Energy, "Level", "Maximum", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    break;
                case LaserTaskCommand.Run:
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Run, "Run", "", 0, "HandleStatusAlertMessage Run", RecipeManagePageVM.RP_Delay_Value));
                    break;
                case LaserTaskCommand.Stop:
                    _FlowControl.AddTask(new LaserTask(CurrentLaser, LaserTaskCommand.Stop, "Stop", "", 0, "HandleStatusAlertMessage Stop", RecipeManagePageVM.RP_Delay_Value));
                    break;
            }
        }

        private void HandleRecipeTraceReloadRequestMessage(object recipient, RecipeTraceReloadRequestMessage message)
        {
            if (IsBusy)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeTrace", "Reload", "流程執行中，忽略 Recipe 重載請求"));
                return;
            }
            if (RecipeManagePageVM == null)
                return;

            if (string.IsNullOrEmpty(message.FilePath) || !File.Exists(message.FilePath))
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeTrace", "Reload", $"檔案不存在：{message.FilePath}"));
                return;
            }

            StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
            StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
            StatusAlertWindowVM.ButtonType = 1;
            StatusAlertWindowVM.AlertMessage = $"確定載入並套用 Recipe：{message.FilePath}";
            var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
            alertWindow.Owner = Application.Current.MainWindow;
            alertWindow.ShowDialog();
            if (!StatusAlertWindowVM.IsOKPressed)
                return;

            RecipeManagePageVM.LoadRecipeFromPath(message.FilePath);
            _Messenger?.Send(new LogMessage(LogSource.UI, "RecipeTrace", "Reload", $"已重新載入並套用：{message.FilePath}"));
        }

        private async void HandleEnergyMaxTaskCommandMessage(object recipient, EnergyMaxTaskCommandMessage message)
        {
            if (_Disposed)
                return;
            try
            {
                switch (message.Instruction)
                {
                    case EnergyMaxTaskCommand.CallbackForUpdateValue:
                        var isSuccess = message.Parameters.ContainsKey("IsSuccess")
                            ? bool.Parse(message.Parameters["IsSuccess"])
                            : false;
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "EnergyMax", "CallbackForUpdateValue",
                            isSuccess ? "OK" : "Fail"));

                        if (_Disposed || _EnergyMaxModule == null)
                            return;

                        double capturedAttenValue = CurrentAttenValue;

                        double peakVal = await Task.Run(async () =>
                        {
                            if (_Disposed || _EnergyMaxModule == null)
                                return 0.0;

                            double tmpVal = _EnergyMaxModule.EnergyValue;
                            for (int i = 0; i < 10; i++)
                            {
                                if (_Disposed || _EnergyMaxModule == null)
                                    return tmpVal;
                                await Task.Delay(200).ConfigureAwait(false);
                                double current = _EnergyMaxModule.EnergyValue;
                                Debug.WriteLine($"EnergyMax:{capturedAttenValue}, {tmpVal}, {current}");
                                tmpVal = Math.Max(tmpVal, current);
                            }
                            return tmpVal;
                        }).ConfigureAwait(false);

                        if (_Disposed)
                            return;

                        var dispatcher = _uiDispatcher;
                        if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
                            return;

                        await dispatcher.InvokeAsync(() =>
                        {
                            if (_Disposed)
                                return;

                            var point = new DataPoint(capturedAttenValue, peakVal);

                            PFCDataSeries.Add(point);
                            UpdateAllCharts(1);

                            if (EnergyMaxControlVM != null)
                            {
                                EnergyMaxControlVM.PFCDataSeries.Add(point);
                                EnergyMaxControlVM.UpdateAllCharts();
                            }
                        });
                        break;
                }
            }
            catch (Exception ex)
            {
                if (!_Disposed)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "EnergyMax", "HandleCallback", ex.Message));
                }
            }
        }

        private void HandleBeamViewTaskCommandMessage(object recipient, BeamViewTaskCommandMessage message)
        {
            try
            {
                switch (message.Instruction)
                {
                    case BeamViewTaskCommand.RefreshProfile:
                        var isSuccess = message.Parameters.ContainsKey("IsSuccess") ? bool.Parse(message.Parameters["IsSuccess"]) : false;
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "BeamView", "RefreshProfileCommand", $"更新Profile"));
                        if (isSuccess)
                        {
                            OnPropertyChanged(nameof(BeamViewImageSource));
                            OnPropertyChanged(nameof(BeamViewFileName));
                            OnPropertyChanged(nameof(BeamViewFileDateTime));
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "BeamView", "HandleTaskCommand", ex.Message));
            }
        }

        private void HandleLaserTaskCommandMessage(object recipient, LaserTaskCommandMessage message)
        {
            switch (message.Instruction)
            {
                case LaserTaskCommand.Attenuator:
                    var isSuccess = message.Parameters.ContainsKey("IsSuccess") ? bool.Parse(message.Parameters["IsSuccess"]) : false;
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Laser Attenuator Set", "Attenuator", isSuccess ? "OK" : "Fail"));
                    if (isSuccess)
                    {
                        CurrentAttenValue = message.Parameters.ContainsKey("Value") ? double.Parse(message.Parameters["Value"]) : 0;
                    }
                    break;
            }
        }

        private void HandleACSTaskCommandMessage(object recipient, ACSTaskCommandMessage message)
        {
            MotionPositionsModel motion_XY_LaserOffset;
            ACS.SPiiPlusNET.Axis axis;
            ACS.SPiiPlusNET.Axis axis2;
            double position;
            double dependencyPosition;
            switch (message.Instruction)
            {
                case MotionTaskCommand.MoveTo_Position:
                    motion_XY_LaserOffset = MotionPositionsDatas.Select(x => x.Clone()).ToList().FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
                    axis = message.Parameters.ContainsKey("Axis") ? (ACS.SPiiPlusNET.Axis)System.Enum.Parse(typeof(ACS.SPiiPlusNET.Axis), message.Parameters["Axis"]) : ACS.SPiiPlusNET.Axis.ACSC_NONE;
                    position = message.Parameters.ContainsKey("Position") ? double.Parse(message.Parameters["Position"]) : 0;
                    if (axis == MotionDashboardViewModel.AxisX)
                    {
                        //_Messenger?.Send(new LogMessage(LogSource.SYS, $"ACS AxisX Move To {position}", "Move", isSuccess ? "OK" : "Fail"));
                        DXFVM.SpotLightPosX = position - motion_XY_LaserOffset.Position_x;
                    }
                    else if (axis == MotionDashboardViewModel.AxisY)
                    {
                        //_Messenger?.Send(new LogMessage(LogSource.SYS, $"ACS AxisY Move To {position}", "Move", isSuccess ? "OK" : "Fail"));
                        //DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (position - motion_XY_LaserOffset.Position_y);
                        DXFVM.SpotLightPosY = position - motion_XY_LaserOffset.Position_y;
                    }
                    break;
                case MotionTaskCommand.MoveTo_Position_Axes:
                    {
                        motion_XY_LaserOffset = MotionPositionsDatas.Select(x => x.Clone()).ToList().FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
                        axis = message.Parameters.ContainsKey("Axis") ? (ACS.SPiiPlusNET.Axis)System.Enum.Parse(typeof(ACS.SPiiPlusNET.Axis), message.Parameters["Axis"]) : ACS.SPiiPlusNET.Axis.ACSC_NONE;
                        position = message.Parameters.ContainsKey("Position") ? double.Parse(message.Parameters["Position"]) : 0;
                        axis2 = message.Parameters.ContainsKey("DependencyAxis") ? (ACS.SPiiPlusNET.Axis)System.Enum.Parse(typeof(ACS.SPiiPlusNET.Axis), message.Parameters["DependencyAxis"]) : ACS.SPiiPlusNET.Axis.ACSC_NONE;
                        dependencyPosition = message.Parameters.ContainsKey("DependencyPosition") ? double.Parse(message.Parameters["DependencyPosition"]) : 0;
                        if (axis == MotionDashboardViewModel.AxisX)
                        {
                            //DXFVM.SpotLightPosX = MotionDashboardViewModel.StagePosXValue - motion_XY_LaserOffset.Position_x;
                            DXFVM.SpotLightPosX = position - motion_XY_LaserOffset.Position_x;
                        }
                        if (axis2 == MotionDashboardViewModel.AxisY)
                        {
                            //DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (dependencyPosition - motion_XY_LaserOffset.Position_y);
                            DXFVM.SpotLightPosY = dependencyPosition - motion_XY_LaserOffset.Position_y;
                        }
                        break;
                    }
                case MotionTaskCommand.Set_PEG:
                    {
                        position = message.Parameters.ContainsKey("Position") ? double.Parse(message.Parameters["Position"]) : 0;
                        dependencyPosition = message.Parameters.ContainsKey("DependencyPosition") ? double.Parse(message.Parameters["DependencyPosition"]) : 0;
                        _AcsControllerService.ConfigurePegForXAxisPointArray(
                        AxisX, "PEG_ARRAY_X",
                        firstIndex: (int)position,
                        lastIndex: (int)dependencyPosition - 1,
                        pulseWidthMs: 0.5,
                        tbNumber: 0,
                        tbPeriodMs: 1.0,
                        randMode: 0);
                        break;
                    }
                case MotionTaskCommand.Run_Buffer:
                    {
                        var programBuffer = message.Parameters.ContainsKey("ProgramBuffer") ? (ACS.SPiiPlusNET.ProgramBuffer)System.Enum.Parse(typeof(ACS.SPiiPlusNET.ProgramBuffer), message.Parameters["ProgramBuffer"]) : ACS.SPiiPlusNET.ProgramBuffer.ACSC_NONE;
                        if (programBuffer == ProgramBuffer.ACSC_BUFFER_0)
                            _HasRunMotorHomeAxisXBuffer = true;
                        if (programBuffer == ProgramBuffer.ACSC_BUFFER_1)
                            _HasRunMotorHomeAxisYBuffer = true;
                        if (programBuffer == ProgramBuffer.ACSC_BUFFER_2)
                            _HasRunMotorHomeAxisZBuffer = true;
                        _Messenger?.Send(new LogMessage(
                            LogSource.SYS,
                            "ACS",
                            "Run_Buffer",
                            $"ProgramBuffer={programBuffer}, " +
                            $"HasRunX={_HasRunMotorHomeAxisXBuffer}, " +
                            $"HasRunY={_HasRunMotorHomeAxisYBuffer}, " +
                            $"HasRunZ={_HasRunMotorHomeAxisZBuffer}"));
                        break;
                    }
            }
        }

        private void HandleTaskFlowControlMessage(object recipient, TaskFlowControlMessage message)
        {
            switch (message.Instruction)
            {
                case FlowControlTaskCommand.UpgradeProcess:
                    var finishedTaskCount = message.Parameters.ContainsKey("FinishedTaskCount") ? int.Parse(message.Parameters["FinishedTaskCount"]) : 0;
                    var queueTaskCount = message.Parameters.ContainsKey("QueueTaskCount") ? int.Parse(message.Parameters["QueueTaskCount"]) : 0;
                    if (queueTaskCount <= 0) queueTaskCount = 1;
                    TaskProgress = Math.Round(100.0 * finishedTaskCount / queueTaskCount, 1);
                    SelectedIndexFlowControlHistory = finishedTaskCount - 1;
                    if (null != _taskStartTime)
                        _taskElapsed = DateTime.Now - _taskStartTime.Value;
                    OnPropertyChanged(nameof(TaskElapsedTimeString));
                    //ExtraTimeSec = _RefProcessTimeMs;
                    break;
                case FlowControlTaskCommand.Reset:
                    SyncSpotLightToStage();
                    MotionDashboardViewModel?.SetAxisDataAsDefault();
                    Debug.WriteLine($"Reset:SpotLigh({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue})");
                    break;
                case FlowControlTaskCommand.Start:
                    {
                        _taskStartTime = DateTime.Now;
                        _taskElapsed = TimeSpan.Zero;
                        _taskTimer.Start();
                        OnPropertyChanged(nameof(TaskElapsedTimeString));
                        SyncSpotLightToStage();
                        MotionDashboardViewModel?.SetAxisDataAsDefault();
                        break;
                    }
                case FlowControlTaskCommand.Stop:
                    {
                        if (_taskStartTime.HasValue)
                        {
                            if (_AcsControllerService.IsConnected)
                            {
                                _AcsControllerService.HaltAllSystemAxes();
                            }
                            _taskElapsed = DateTime.Now - _taskStartTime.Value;
                            _taskTimer.Stop();
                            OnPropertyChanged(nameof(TaskElapsedTimeString));
                            SyncSpotLightToStage();
                            MotionDashboardViewModel?.SetAxisDataAsDefault();
                        }
                        break;
                    }
            }
        }

        private void HandleIOControlEventMessage(object recipient, IOControlEventData message)
        {
            if (message.Direction == IOControlDirection.Output)
            {
                var diosettingVM = DOPorts.FirstOrDefault(d => d.Port == message.Port && d.Bit == message.Bit);
                if (null != diosettingVM)
                {
                    if (diosettingVM.Port == 2 && diosettingVM.Bit == 0)
                    {
                        RecipeManagePageVM.VacumnStatus = message.Status;
                    }
                    diosettingVM.Value = message.Status;
                    ToggleDO(message.Port, message.Bit);
                }
            }
        }

        private void HandleAxisEventDataMessage(object recipient, AxisEventData message)
        {
            MotionPositionsModel motionPositionsModel = MotionPositionsDatas.Select(x => x.Clone()).ToList().FirstOrDefault(x => x.Name == message._msg);
            if (null != motionPositionsModel)
            {
                _AcsControllerService.MoveAxesToPoint(new ACS.SPiiPlusNET.Axis[] { AxisX, AxisY, ACS.SPiiPlusNET.Axis.ACSC_NONE }, new double[] { motionPositionsModel.Position_x, motionPositionsModel.Position_y, 0 });
                _Messenger?.Send(new LogMessage(LogSource.SYS, "HandleAcsMoveTaskMessage", "GO", $"({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue}) > ({motionPositionsModel.Position_x}, {motionPositionsModel.Position_y})"));
            }
        }

        private void HandleLoginWindowMessage(object recipient, LoginWindowMessage message)
        {
            switch (message._Action)
            {
                case "Login":
                    switch (message._AuthEnum)
                    {
                        case AuthEnum.Admin:
                            UserMode = 0;
                            break;

                        case AuthEnum.Engineer:
                            UserMode = 1;
                            break;

                        case AuthEnum.Operator:
                        default:
                            UserMode = 2;
                            break;
                    }

                    {
                        const string accountPrefix = "Account:";
                        string loginAccount = message._Message != null && message._Message.StartsWith(accountPrefix, StringComparison.Ordinal)
                            ? message._Message.Substring(accountPrefix.Length)
                            : null;
                        Model.RecipeTrace.CurrentAccount = loginAccount;
                        Model.RecipeTrace.Write("LOGIN", $"Level={message._AuthEnum}");
                    }

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "User Switch",
                        message._Action,
                        $"切換至 {message._AuthEnum} | {message._Message}"));
                    break;

                case "LoginFailed":
                    UserMode = 2;
                    Model.RecipeTrace.CurrentAccount = null;

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "User Switch",
                        "LoginFailed",
                        $"登入失敗，強制 Operator | {message._Message}"));
                    break;

                case "Logout":
                    Model.RecipeTrace.Write("LOGOUT", "");
                    UserMode = 2;
                    Model.RecipeTrace.CurrentAccount = null;

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "User Switch",
                        "Logout",
                        "登出成功"));
                    break;

                case "Cancel":
                    UserMode = 2;
                    Model.RecipeTrace.CurrentAccount = null;

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS,
                        "User Switch",
                        "Cancel",
                        "未登入，使用 Operator 模式啟動"));
                    break;
            }
        }

        #endregion

        #region Event Handlers - IO / FlowControl / Status

        private void OnIOControlStatusChanged(object sender, IOStatusChangedEventArgs e)
        {
            if (_Disposed)
                return;

            if (e.Port.HasValue && e.Value.HasValue)
            {
                int port = e.Port.Value;
                int value = e.Value.Value;
                if (!IOCardName.Contains("DemoDevice"))
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "IO訊號變化", $"{e.Direction} Port:{e.Port.Value}", $"{e.Value}"));
                }
                for (int i = 0; i < 8; i++)
                {
                    bool newValue = ((value >> i) & 0x01) != 0;
                    DioSettingModel model = null;
                    if (e.Direction == IOControlDirection.Output)
                    {
                        model = DOPorts[port * 8 + i];
                    }
                    else if (e.Direction == IOControlDirection.Input)
                    {
                        model = DIPorts[port * 8 + i];
                    }
                    if (model?.Value != newValue)
                    {
                        var dispatcher = _uiDispatcher;
                        if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
                            return;

                        dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (!_Disposed)
                            {
                                model.Value = newValue;
                            }
                        }));
                    }
                }

                if (!_Disposed && DIPorts != null && DIPorts.Count > 0 && !DIPorts[0].Value) //緊急停止
                {
                    if (DOPorts != null && DOPorts.Count > 3)
                    {
                        DOPorts[3].Value = true;
                    }
                }

                if (!_Disposed)
                {
                    SyncAlertTowerFromDOPorts();
                }
            }
        }

        private void OnFlowControlTaskStarted(IDeviceTask task)
        {
            if (task == null)
                return;

            string stepName = task.GetType().Name;
            string description = task.Description ?? string.Empty;

            if (task is FlowTask flowTask)
                stepName = flowTask.Action.ToString();

            UpdateStartupProgress(stepName, description, TaskProgress);
        }

        private void OnFlowControlTaskCompleted(IDeviceTask task)
        {
            if (task == null)
                return;

            string stepName = task.GetType().Name;
            string description = $"完成：{task.Description}";

            if (task is FlowTask flowTask)
                stepName = flowTask.Action.ToString();

            UpdateStartupProgress(stepName, description, TaskProgress);
        }

        private void OnFlowControlTaskFailed(IDeviceTask task, Exception ex)
        {
            string stepName = task?.GetType().Name ?? "Unknown";
            string description = ex == null
                ? $"取消：{task?.Description}"
                : $"失敗：{task?.Description}，{ex.Message}";

            UpdateStartupProgress(stepName, description, TaskProgress);
        }

        private async Task CheckStatusAsync()
        {
            bool suppressAbort = _IsInitializingRecipe && !_InitializationRecipeCompleted;

            bool isErrorCodeAlertWindowOpen =
                Application.Current != null &&
                Application.Current.Windows
                    .OfType<ErrorCodeAlertWindow>()
                    .Any(w => w.IsVisible);

            bool needToShowErrorCodeWindow = false;

            if (DIPorts != null)
            {
                for (int i = 0; i < DIPorts.Count; i++)
                {
                    switch (i)
                    {
                        case 0: // 緊急停止 10601
                            {
                                const int errorCode = 10601;

                                if (!DIPorts[i].Value)
                                {
                                    if (DOPorts != null && DOPorts.Count > 3)
                                    {
                                        DOPorts[3].Value = true;
                                        SyncAlertTowerFromDOPorts();
                                    }

                                    AddActiveErrorCode(
                                        errorCode,
                                        "緊急停機 Emergency Stop",
                                        "安全迴路 Safety",
                                        "緊急停止 Emergency Stop",
                                        ref needToShowErrorCodeWindow);

                                    if (IsLaserConnected && !ErrorCodeAlertWindowVM.IsErrorCheckByPass && _LaserControlModule != null)
                                    {
                                        await Task.Run(async () =>
                                        {
                                            await _LaserControlModule.StopAsync();
                                            await Task.Delay(1000);
                                        });
                                    }

                                    RequestFlowAbortIfNeeded(errorCode, "緊急停止 Emergency Stop");
                                }
                                else
                                {
                                    RemoveActiveErrorCode(errorCode);
                                }

                                break;
                            }

                        case 1: // 門檢 15610
                            {
                                const int errorCode = 15610;

                                if (!DIPorts[i].Value && !ErrorCodeAlertWindowVM.IsDoorCheckByPass)
                                {
                                    if (DOPorts != null && DOPorts.Count > 0)
                                    {
                                        DOPorts[0].Value = true;
                                        SyncAlertTowerFromDOPorts();
                                    }

                                    AddActiveErrorCode(
                                        errorCode,
                                        "警告停機 Warning - Stop",
                                        "連續偵測 Continuous",
                                        "門檢 Door Check",
                                        ref needToShowErrorCodeWindow);

                                    if (IsLaserConnected && !ErrorCodeAlertWindowVM.IsErrorCheckByPass && _LaserControlModule != null)
                                    {
                                        AddLaserShutdownTask(
                                            SelectedLaserSettingItem?.Clone().WaveLength,
                                            1000,
                                            "Door Check, Laser Off");

                                        await Task.Run(async () =>
                                        {
                                            await _LaserControlModule.ShutdownAsync();
                                            await _LaserControlModule.StopAsync();
                                            await Task.Delay(1000);
                                        });
                                    }

                                    RequestFlowAbortIfNeeded(errorCode, "門檢 Door Check");
                                }
                                else
                                {
                                    RemoveActiveErrorCode(errorCode);
                                }

                                break;
                            }
                    }
                }
            }

            if (_AcsControllerService != null)
            {
                const int acsNotConnectedErrorCode = 20301;

                if (!_AcsControllerService.IsConnected)
                {
                    AddActiveErrorCode(
                        acsNotConnectedErrorCode,
                        "警告停機 Warning - Stop",
                        "執行前後 Pre/Post",
                        "平移台控制器尚未連線 Stage controller not connected",
                        ref needToShowErrorCodeWindow);

                    RequestFlowAbortIfNeeded(
                        acsNotConnectedErrorCode,
                        "ACS controller not connected.");
                }
                else
                {
                    RemoveActiveErrorCode(acsNotConnectedErrorCode);

                    if (_HasRunMotorHomeAxisXBuffer && !IsAxisHomeRequired(AxisX))
                    {
                        const int errorCode = 15309;

                        AddActiveErrorCode(
                            errorCode,
                            "警告停機 Warning - Stop",
                            "軸狀態 Axis Status",
                            "AxisX 尚未回 Home",
                            ref needToShowErrorCodeWindow);

                        RequestFlowAbortIfNeeded(errorCode, "AxisX 尚未回 Home");
                    }
                    else
                    {
                        RemoveActiveErrorCode(15309);
                    }

                    if (_HasRunMotorHomeAxisYBuffer && !IsAxisHomeRequired(AxisY))
                    {
                        const int errorCode = 15319;

                        AddActiveErrorCode(
                            errorCode,
                            "警告停機 Warning - Stop",
                            "軸狀態 Axis Status",
                            "AxisY 尚未回 Home",
                            ref needToShowErrorCodeWindow);

                        RequestFlowAbortIfNeeded(errorCode, "AxisY 尚未回 Home");
                    }
                    else
                    {
                        RemoveActiveErrorCode(15319);
                    }

                    if (IsAxisHomeRequired(AxisX) && IsAxisHomeRequired(AxisY) && MotionDashboardViewModel != null && MotionStatus != null)
                    {
                        foreach (var axis in MotionDashboardViewModel.AxisDatas)
                        {
                            string targetAxis = "";
                            int basicCode = 0;

                            switch (axis.MotionAxis)
                            {
                                case MotionAxis.X:
                                    targetAxis = "X";
                                    basicCode = 15303;
                                    break;
                                case MotionAxis.Y:
                                    targetAxis = "Y";
                                    basicCode = 15313;
                                    break;
                                case MotionAxis.Z:
                                    targetAxis = "Z";
                                    basicCode = 15323;
                                    break;
                                case MotionAxis.R:
                                    targetAxis = "R";
                                    basicCode = 15353;
                                    break;
                                case MotionAxis.T1:
                                    targetAxis = "T1";
                                    basicCode = 15333;
                                    break;
                                case MotionAxis.T2:
                                    targetAxis = "T2";
                                    basicCode = 15343;
                                    break;
                                default:
                                    continue;
                            }

                            UpdateAxisLimitError(
                                MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_R_LIMIT"),
                                axis.RightLimit,
                                basicCode + 1,
                                $"{targetAxis} RightLimit",
                                ref needToShowErrorCodeWindow);

                            UpdateAxisLimitError(
                                MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_L_LIMIT"),
                                axis.LeftLimit,
                                basicCode + 0,
                                $"{targetAxis} LeftLimit",
                                ref needToShowErrorCodeWindow);

                            UpdateAxisLimitError(
                                MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_SRLIMIT"),
                                axis.SoftwareRightLimit,
                                basicCode + 3,
                                $"{targetAxis} SoftwareRightLimit",
                                ref needToShowErrorCodeWindow);

                            UpdateAxisLimitError(
                                MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_SLLIMIT"),
                                axis.SoftwareLeftLimit,
                                basicCode + 2,
                                $"{targetAxis} SoftwareLeftLimit",
                                ref needToShowErrorCodeWindow);

                            var msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_ACCELE");
                            if (msm != null)
                                msm.Value = axis.IsAccelerating;

                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_ENABLED");
                            if (msm != null)
                                msm.Value = axis.IsEnable;

                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}__INPOS");
                            if (msm != null)
                                msm.Value = axis.IsInPosition;

                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}____MOV");
                            if (msm != null)
                                msm.Value = axis.IsMoving;
                        }
                    }
                }
            }

            if (_EnergyMaxModule != null && !_IsEnergyMaxInitializing)
            {
                const int errorCode = 20701;
                bool isError = !_EnergyMaxModule.IsConnected;

                UpdateActiveErrorCode(
                    isError,
                    errorCode,
                    "警告停機 Warning - Stop",
                    "執行前後 Pre/Post",
                    "EnergyMax 尚未連線 EnergyMax not connected",
                    ref needToShowErrorCodeWindow);

                if (isError)
                    RequestFlowAbortIfNeeded(errorCode, "EnergyMax not connected.");
            }

            if (_BeamViewControlVM != null)
            {
                const int errorCode = 20801;
                bool isError = !_BeamViewControlVM.IsConnected;

                UpdateActiveErrorCode(
                    isError,
                    errorCode,
                    "警告停機 Warning - Stop",
                    "執行前後 Pre/Post",
                    "BeamView 尚未連線 BeamView not connected",
                    ref needToShowErrorCodeWindow);

                if (isError)
                    RequestFlowAbortIfNeeded(errorCode, "BeamView not connected.");
            }

            bool hasSafetyCriticalError = ErrorCodeAlertWindowVM?.ErrorCodeDatas?
                .Any(c => IsSafetyCriticalErrorCode(c.Code)) == true;

            bool shouldShowErrorWindow = needToShowErrorCodeWindow && !ErrorCodeAlertWindowVM.IsErrorCheckByPass 
                && (!suppressAbort || hasSafetyCriticalError);

            if (!isErrorCodeAlertWindowOpen && shouldShowErrorWindow)
            {
                if (_ErrorCodeAlertWindowSingleton == null || !_ErrorCodeAlertWindowSingleton.IsVisible)
                {
                    _ErrorCodeAlertWindowSingleton = new ErrorCodeAlertWindow(_Messenger, ErrorCodeAlertWindowVM);

                    var owner = Application.Current != null ? Application.Current.MainWindow : null;
                    if (owner != null && !ReferenceEquals(owner, _ErrorCodeAlertWindowSingleton))
                    {
                        _ErrorCodeAlertWindowSingleton.Owner = owner;
                    }

                    _ErrorCodeAlertWindowSingleton.Closed += (s, e) => _ErrorCodeAlertWindowSingleton = null;
                    _ErrorCodeAlertWindowSingleton.Show();
                }
                else
                {
                    _ErrorCodeAlertWindowSingleton.Activate();
                }

                if (_FlowControlAbort)
                {
                    FlowControlStopCommand.Execute(null);
                }

                await Task.Delay(1000);
            }
        }

        #endregion

        #region File / Data Operations

        private IEnumerable<DioSettingModel> LoadDioSettings()
        {
            var list = new List<DioSettingModel>();

            if (DioSettingDatas == null || DioSettingDatas.Count < 96)
            {
                _Messenger?.Send(new LogMessage(
                    LogSource.SYS,
                    "LoadDioSettings",
                    "DioSettingDatas",
                    $"資料不足，Count={DioSettingDatas?.Count ?? 0}，預期至少 96 筆"));
                //return list;
            }

            // DI/DO: 4 ports, 8 bits each
            for (int port = 0; port < 4; port++)
            {
                for (int bit = 0; bit < 8; bit++)
                {
                    // DI
                    int DIIndex = port * 8 + bit;
                    list.Add(new DioSettingModel
                    {
                        Index = DIIndex,
                        Name = string.IsNullOrEmpty(DioSettingDatas[DIIndex].Name) ? $"DI{port * 8 + bit:000}" : DioSettingDatas[DIIndex].Name,
                        Type = DioSettingDatas[DIIndex].Type,
                        Inverse = DioSettingDatas[DIIndex].Inverse,
                        Delay = DioSettingDatas[DIIndex].Delay,
                        Reset = DioSettingDatas[DIIndex].Reset,
                        Count = DioSettingDatas[DIIndex].Count,
                        Init = DioSettingDatas[DIIndex].Init,
                        Value = false,
                        Port = port,
                        Bit = bit
                    });

                    // DO
                    int DOIndex = 32 + port * 8 + bit;
                    list.Add(new DioSettingModel
                    {
                        Index = port * 8 + bit,
                        Name = string.IsNullOrEmpty(DioSettingDatas[DOIndex].Name) ? $"DO{port * 8 + bit:000}" : DioSettingDatas[DOIndex].Name,
                        Type = DioSettingDatas[DOIndex].Type,
                        Inverse = DioSettingDatas[DOIndex].Inverse,
                        Delay = DioSettingDatas[DOIndex].Delay,
                        Reset = DioSettingDatas[DOIndex].Reset,
                        Count = DioSettingDatas[DOIndex].Count,
                        Init = DioSettingDatas[DOIndex].Init,
                        Value = false,
                        Port = port,
                        Bit = bit
                    });

                    // Flag
                    int DFlagIndex = 64 + port * 8 + bit;
                    list.Add(new DioSettingModel
                    {
                        Index = port * 8 + bit,
                        Name = string.IsNullOrEmpty(DioSettingDatas[DFlagIndex].Name) ? $"Flag{port * 8 + bit:000}" : DioSettingDatas[DFlagIndex].Name,
                        Type = DioSettingDatas[DFlagIndex].Type,
                        Inverse = DioSettingDatas[DFlagIndex].Inverse,
                        Delay = DioSettingDatas[DFlagIndex].Delay,
                        Reset = DioSettingDatas[DFlagIndex].Reset,
                        Count = DioSettingDatas[DFlagIndex].Count,
                        Init = DioSettingDatas[DFlagIndex].Init,
                        Value = false,
                        Port = port,
                        Bit = bit
                    });
                }
            }
            return list;
        }

        private void LoadDXFFile()
        {
            ClearFiles(DxfTempFilePath, "dxf");
            AddtoChuckOffsetX = AddtoChuckOffsetY = 0;
            DXFVM.DrawThick = 0.33;
            DXFVM.LoadDxfFile();
            DxfFilePath = DXFVM.PathDXFFile;
            Model.RecipeTrace.Write("LOAD_DXF", $"File={DxfFilePath}");
            SelectedDXFControl = DXFVM;
            DXFSegmentsListItems = new ObservableCollection<DxfPathInfo>(DXFVM.AllParsedModels.SelectMany(m => m.Paths));
            foreach (var cell in DXFSegmentsListItems)
            {
                if (cell.Bounds.Width <= 40 && cell.Bounds.Height < 40)
                {
                    cell.ControlParameter = "Galvo";
                    cell.LaserParameter = SelectedLaserSettingItem.Name;
                }
                else
                {
                    cell.ControlParameter = "FixedBeam";
                    cell.LaserParameter = SelectedLaserSettingItem.Name;
                }
                cell.LayerName = $"{cell.ControlParameter}_{cell.LaserParameter}";
                DXFVM.SelectedDxfModel = cell;
                DXFVM.SaveDxfFile(cell.Handle, $"{DxfTempFilePath}{cell.SegmentName}.dxf");
            }
            var tmpDXFVM = new DxfCanvasUserControlModel()
            {
                DxfVersion = DxfAcadVersion.R14
            };
            tmpDXFVM.LoadDxfFiles(DxfTempFilePath);
            tmpDXFVM.SaveDxfFile(tmpDXFVM.AllParsedModels.SelectMany(m => m.Paths).ToList(), $"{DxfTempFilePath}ProcessFile.dxf");
        }

        public void LoadPFCFile()
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "PFC Files (*.pfc)|*.pfc|All files (*.*)|*.*",
                InitialDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports")
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LoadPFCFile(openFileDialog.FileName, 1);
            }
        }

        public void LoadPFCFile(string PathDFCFile, int targetIndex)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PathDFCFile) || !File.Exists(PathDFCFile))
                    return;

                var points = new ObservableCollection<DataPoint>();
                var lines = File.ReadAllLines(PathDFCFile, Encoding.UTF8);

                foreach (var line in lines)
                {
                    var parts = line.Split('\t');
                    if (parts.Length >= 2 &&
                        double.TryParse(parts[0], out double x) &&
                        double.TryParse(parts[1], out double y))
                    {
                        points.Add(new DataPoint(Math.Round(x, 3), Math.Round(y, 3)));
                    }
                }
                switch (targetIndex)
                {
                    case 0:
                    default:
                        {
                            PFCDataSeries = points;
                            PFCDataSeries_Home = points;
                            break;
                        }
                    case 1:
                        {
                            PFCDataSeries = points;
                            break;
                        }
                    case 2:
                        {
                            PFCDataSeries_Home = points;
                            break;
                        }
                }
                UpdateAllCharts(targetIndex);
                PFCFileName = Path.GetFileName(PathDFCFile);
                _Messenger?.Send(new LogMessage(LogSource.SYS, "PFC檔案載入", PathDFCFile, $"共載入 {points.Count} 筆座標"));
            }
            catch (Exception ex)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "PFC檔案載入失敗", PathDFCFile, ex.Message));
            }
        }

        private void LoadLaserSettingPFC(string fileName, int targetIndex)
        {
            if (!string.IsNullOrWhiteSpace(fileName))
                LoadPFCFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports", fileName), targetIndex);
        }

        public void UpdateAllCharts(int targetIndex)
        {
            switch (targetIndex)
            {
                case 0:
                default:
                    {
                        PFCSeries_Home.Points.Clear();
                        PFCSeries_Home.Points.AddRange(PFCDataSeries_Home);
                        PFCPlotModel_Home.InvalidatePlot(true);
                        PFCSeries.Points.Clear();
                        PFCSeries.Points.AddRange(PFCDataSeries);
                        PFCPlotModel.InvalidatePlot(true);
                        break;
                    }
                case 1:
                    {
                        PFCSeries.Points.Clear();
                        PFCSeries.Points.AddRange(PFCDataSeries);
                        PFCPlotModel.InvalidatePlot(true);
                        break;
                    }
                case 2:
                    {
                        PFCSeries_Home.Points.Clear();
                        PFCSeries_Home.Points.AddRange(PFCDataSeries_Home);
                        PFCPlotModel_Home.InvalidatePlot(true);
                        break;
                    }
            }
        }

        public void ClearFiles(string directoryPath, string subTitle)
        {
            if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
                return;

            var files = Directory.GetFiles(directoryPath, $"*.{subTitle}");
            foreach (var file in files)
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception ex)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "清理DXF暫存檔失敗", file, ex.Message));
                }
            }
        }

        #endregion

        #region Safety / Status Helpers

        private void SyncAlertTowerFromDOPorts()
        {
            const int RedLightIndex = 0;
            const int YellowLightIndex = 1;
            const int GreenLightIndex = 2;

            if (AlertTowerUserControlModel == null)
                return;

            if (DOPorts.Count > GreenLightIndex)
            {
                //AlertTowerUserControlModel.IsRedLightOn = DOPorts[RedLightIndex].Value;
                //AlertTowerUserControlModel.IsYellowLightOn = DOPorts[YellowLightIndex].Value;
                //AlertTowerUserControlModel.IsGreenLightOn = DOPorts[GreenLightIndex].Value;
                AlertTowerUserControlModel.RedState = DOPorts[RedLightIndex].Value ? TowerLightState.Blink : TowerLightState.Off;
                AlertTowerUserControlModel.YellowState = DOPorts[YellowLightIndex].Value ? TowerLightState.Blink : TowerLightState.Off;
                AlertTowerUserControlModel.GreenState = DOPorts[GreenLightIndex].Value ? TowerLightState.Blink : TowerLightState.Off;
            }
        }

        public void SyncAlertWindowPositions(double windowLeft, double windowTop,
                                             double windowWidth, double windowHeight)
        {
            int centerX = (int)windowLeft + (int)(windowWidth / 2);
            int centerY = (int)windowTop + (int)(windowHeight / 2);

            StatusAlertWindowVM.Left = centerX;
            StatusAlertWindowVM.Top = centerY;

            ErrorCodeAlertWindowVM.Left = 24;
            ErrorCodeAlertWindowVM.Top = 24;
        }
        private bool CanSyncSpotLight()
        {
            return DXFVM != null &&
                   MotionDashboardViewModel != null &&
                   MotionPositionsDatas != null &&
                   MotionPositionsDatas.Any(x => x.Name == "XY_Pos_LaserOffset");
        }

        private void SyncSpotLightToStage()
        {
            if (!CanSyncSpotLight())
                return;

            var motion_XY_LaserOffset = MotionPositionsDatas
                .Select(x => x.Clone())
                .FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");

            if (motion_XY_LaserOffset == null)
                return;

            DXFVM.SpotLightPosX = MotionDashboardViewModel.StagePosXValue - motion_XY_LaserOffset.Position_x;
            DXFVM.SpotLightPosY = MotionDashboardViewModel.StagePosYValue - motion_XY_LaserOffset.Position_y;
        }

        private bool IsAxisHomeRequired(ACS.SPiiPlusNET.Axis axis)
        {
            if (MotionDashboardViewModel == null)
                return false;

            if (axis == AxisX)
                return MotionDashboardViewModel.MotorHomeAxisXBuffer != ProgramBuffer.ACSC_NONE;

            if (axis == AxisY)
                return MotionDashboardViewModel.MotorHomeAxisYBuffer != ProgramBuffer.ACSC_NONE;

            if (axis == AxisZ)
                return MotionDashboardViewModel.MotorHomeAxisZBuffer != ProgramBuffer.ACSC_NONE;

            return false;
        }

        private void RequestFlowAbortIfNeeded(int errorCode, string reason)
        {
            if (!ShouldAbortForErrorCode(errorCode))
                return;

            if (!_FlowControlAbort && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
            {
#if DEBUG
                Debug.WriteLine($"RequestFlowAbortIfNeeded: {errorCode}, {reason}");
#else
                    _FlowControlAbort = true;
#endif
                _InitializationAbortReason = reason;
            }
        }

        private bool ShouldAbortForErrorCode(int errorCode)
        {
            bool suppressAbort = _IsInitializingRecipe && !_InitializationRecipeCompleted;

            if (IsSafetyCriticalError(errorCode))
                return true;

            if (suppressAbort)
                return false;

            return true;
        }

        private bool IsSafetyCriticalError(int errorCode)
        {
#if DEBUG
            return false;
#else
            return IsSafetyCriticalErrorCode(errorCode);
#endif
        }

        private static bool IsSafetyCriticalErrorCode(int errorCode)
        {
            switch (errorCode)
            {
                case 10601: // Emergency stop
                case 15610: // Door check / interlock
                case 15303: // Axis X Hard Left Limit
                case 15304: // Axis X Hard Right Limit
                case 15305: // Axis X Soft Left Limit
                case 15306: // Axis X Soft Right Limit
                case 15313: // Axis Y Hard Left Limit
                case 15314: // Axis Y Hard Right Limit
                case 15315: // Axis Y Soft Left Limit
                case 15316: // Axis Y Soft Right Limit
                case 15323: // Axis Z Hard Left Limit
                case 15324: // Axis Z Hard Right Limit
                case 15325: // Axis Z Soft Left Limit
                case 15326: // Axis Z Soft Right Limit
                case 15333: // Axis T1 Hard Left Limit
                case 15334: // Axis T1 Hard Right Limit
                case 15335: // Axis T1 Soft Left Limit
                case 15336: // Axis T1 Soft Right Limit
                case 15343: // Axis T2 Hard Left Limit
                case 15344: // Axis T2 Hard Right Limit
                case 15345: // Axis T2 Soft Left Limit
                case 15346: // Axis T2 Soft Right Limit
                case 15353: // Axis R Hard Left Limit
                case 15354: // Axis R Hard Right Limit
                case 15355: // Axis R Soft Left Limit
                case 15356: // Axis R Soft Right Limit
                    return true;

                default:
                    return false;
            }
        }

        private void AddActiveErrorCode(int errorCode, string defaultLevel, string defaultStage, string defaultDescription, ref bool needToShowErrorCodeWindow)
        {
            var errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == errorCode);

            if (errorData != null)
            {
                ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
            }
            else
            {
                ErrorCodeAlertWindowVM.AddErrorCode(
                    new ErrorCodeModel(
                        errorCode,
                        defaultLevel,
                        defaultStage,
                        defaultDescription));
            }

            needToShowErrorCodeWindow = true;
        }

        private void RemoveActiveErrorCode(int errorCode)
        {
            if (ErrorCodeAlertWindowVM != null)
                ErrorCodeAlertWindowVM.RemoveErrorCode(errorCode);
        }

        private void UpdateActiveErrorCode(bool isError, int errorCode, string defaultLevel, string defaultStage, string defaultDescription, ref bool needToShowErrorCodeWindow)
        {
            if (isError)
            {
                AddActiveErrorCode(
                    errorCode,
                    defaultLevel,
                    defaultStage,
                    defaultDescription,
                    ref needToShowErrorCodeWindow);
            }
            else
            {
                RemoveActiveErrorCode(errorCode);
            }
        }

        private void UpdateAxisLimitError(MotionSettingModel statusModel, bool isError, int errorCode, string description, ref bool needToShowErrorCodeWindow)
        {
            if (statusModel != null)
                statusModel.Value = isError;

            if (isError)
            {
                AddActiveErrorCode(
                    errorCode,
                    "警告停機 Warning - Stop",
                    "軸狀態 Axis Status",
                    description,
                    ref needToShowErrorCodeWindow);

                RequestFlowAbortIfNeeded(errorCode, description);
            }
            else
            {
                RemoveActiveErrorCode(errorCode);
            }
        }

        #endregion

        #region Math Helpers

        private double TransferLaserEnergyToAttenuator(double energy)
        {
            if (energy <= 0) return 0.0;
            // 只剩一點時直接回傳該點 Attenuator
            if (PFCDataSeries.Count == 1)
                return PFCDataSeries[0].X;

            // 依 Energy 升冪排序（如有需要）
            var points = PFCDataSeries.OrderBy(p => p.Y).ToList();

            // 若 energy 小於最小 energy，回傳最小 Attenuator
            if (energy <= points[0].Y)
                return points[0].X;

            // 若 energy 大於最大 energy，回傳最大 Attenuator
            if (energy >= points[points.Count - 1].Y)
                return points[points.Count - 1].X;

            for (int i = 0; i < PFCDataSeries.Count - 1; i++)
            {
                var p1 = PFCDataSeries[i];
                var p2 = PFCDataSeries[i + 1];
                if ((energy >= p1.Y && energy <= p2.Y) || (energy >= p2.Y && energy <= p1.Y))
                {
                    double denominator = p2.Y - p1.Y;
                    if (Math.Abs(denominator) < 1e-8)
                    {
                        // 分母為0，回傳p1.X或p2.X皆可
                        return p1.X;
                    }
                    double att = p1.X + (p2.X - p1.X) * (energy - p1.Y) / denominator;
                    return att;
                }
            }
            return 0.0;
        }

        public static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        #endregion

        #region Fields

        private Task _flowControlStartTask;
        private bool _IsInitialized = false;

        private volatile bool _IsInitializingRecipe = false;
        private volatile bool _InitializationRecipeCompleted = false;
        private volatile bool _InitializationRecipeFailed = false;
        private string _InitializationAbortReason = string.Empty;
        private bool _IsDatabaseInitialized = false;

        private double _VisionZoom = 1.0;

        private DataBaseModule _DataBaseModule;
        private readonly IAppConfiguration _Config;
        private readonly RecipeManagerService _RecipeManager;
        private readonly ISQLiteRepository _db;

        private bool _Disposed = false;
        private readonly IMessenger _Messenger;
        private string _TempText = string.Empty;
        private int _TabMainSelectedIndex = 1;
        private string _DxfFilePath = "";
        private string _DxfTempFilePath = "";
        private AlertTowerControlModel _AlertTowerUserControlModel;
        private ClockControlModel _ClockClockUserControlModel = new ClockControlModel();
        private VisionUserControlModel _VisionControlVM;
        private OPTLightControlModel _OPTLightControlModel;
        private RealSenseControlModel _RealSenseControlVM;

        private DispatcherTimer _LaserControlPollingTimer;
        private bool _IsLaserControlPolling = false;
        private int _LaserPollIndex = 0;

        private readonly Dispatcher _uiDispatcher;

        private static readonly string[] _LaserPollKeys = new[]
        {
            "State",
            "TK6SH2.1",
            "TK6SH3.1",
            "TK6SH3.2",
            "EnergyLevel",
            "InterlockStatus",
        };

        private BeamViewUserControlModel _BeamViewControlVM;

        private volatile bool _IsEnergyMaxInitializing = false;
        private EnergyMaxModule _EnergyMaxModule;

        private LaserControlModule _LaserControlModule;

        private LogMessageControlModel _LogMessageControlModel;
        private MotionDashboardControlModel _MotionDashboardViewModel;
        private RecipeManagePageModel _RecipeManagePageModel;
        private RecipeEditorViewModel _RecipeEditorVM;
        private RecipeTraceListModel _RecipeTraceListModel;

        private ErrorCodeAlertWindow _ErrorCodeAlertWindowSingleton;

        private ErrorCodeAlertWindowViewModel _ErrorCodeAlertWindowVM;


        private StatusAlertWindowViewModel _StatusAlertWindowVM;

        private RemoteControlModel _RCMModel;

        private DispatcherTimer _RemoteControlPollingTimer;
        private bool _IsRemoteControlPolling = false;

        private bool _IsRemoteControlOpend = false;
        private string _RemoteControlStatus = string.Empty;

        private bool _FlowControlAbort = false;
        private bool _FlowControlRunningAbort = false;
        private TaskFlowControl _FlowControl;
        private CancellationTokenSource _flowControlCts = new CancellationTokenSource();

        private ObservableCollection<string> _FlowControlHistory = new ObservableCollection<string>();
        private int _SelectedIndexFlowControlHistory = 0;
        private bool _IsBusy = false;

        private DateTime _LastBusyTimeStamp = DateTime.Now;

        private double _TaskProgress = 0;

        private DateTime? _taskStartTime;
        private DispatcherTimer _taskTimer;
        private DispatcherTimer _busySyncTimer;
        private TimeSpan _taskElapsed = TimeSpan.Zero;

        private DispatcherTimer _CheckMachineStatusTimer;

        private int _TabEngSelectedIndex = 0;
        private int _DXF_Count_Max = 9;
        private double _AddtoChuckOffsetX = 0.000;
        private double _AddtoChuckOffsetY = 0.000;
        private double _lastAddtoChuckOffsetX = 0.000;
        private double _lastAddtoChuckOffsetY = 0.000;
        private ObservableCollection<DxfCanvasUserControlModel> _DXFControlList = new ObservableCollection<DxfCanvasUserControlModel>();
        private DxfCanvasUserControlModel _SelectedDXFControl;
        private ObservableCollection<RecipeManager> _RecipeManagerList = new ObservableCollection<RecipeManager>();

        private int _UserMode = 0;

        private bool _IsEngStageSubPageDeleteEnabled = true;
        private bool _HasPointValidationError = false;
        private bool _IsZAxisEnabled = false;

        private LoginWindowViewModel _LoginWindowVM;

        private bool _HasRunMotorHomeAxisXBuffer = false;
        private bool _HasRunMotorHomeAxisYBuffer = false;
        private bool _HasRunMotorHomeAxisZBuffer = false;

        #endregion

        #region Properties

        public double VisionZoom
        {
            get => _VisionZoom;
            set { SetProperty(ref _VisionZoom, value); }
        }

        public bool IsLaserConnected => _LaserControlModule?.IsConnected == true;

        public ErrorCodeAlertWindowViewModel ErrorCodeAlertWindowVM
        {
            get => _ErrorCodeAlertWindowVM;
            set { SetProperty(ref _ErrorCodeAlertWindowVM, value, nameof(ErrorCodeAlertWindowVM)); }
        }

        public StatusAlertWindowViewModel StatusAlertWindowVM
        {
            get => _StatusAlertWindowVM;
            set { SetProperty(ref _StatusAlertWindowVM, value, nameof(StatusAlertWindowVM)); }
        }
        public bool IsRemoteControlOpend
        {
            get => _IsRemoteControlOpend;
            set { SetProperty(ref _IsRemoteControlOpend, value); }
        }

        public string RemoteControlStatus
        {
            get => _RemoteControlStatus;
            set { SetProperty(ref _RemoteControlStatus, value); }
        }

        public CancellationToken FlowControlToken => _flowControlCts.Token;

        public IEnumerable<IDeviceTask> PendingTasks => _FlowControl.PendingTasks;

        public ObservableCollection<string> FlowControlHistory
        {
            get => _FlowControlHistory;
            set { SetProperty(ref _FlowControlHistory, value); }
        }

        public int SelectedIndexFlowControlHistory
        {
            get => _SelectedIndexFlowControlHistory;
            set { SetProperty(ref _SelectedIndexFlowControlHistory, value); }
        }

        public bool IsBusy
        {
            get => _IsBusy;
            set { SetProperty(ref _IsBusy, value); }
        }

        public double TaskProgress
        {
            get => _TaskProgress;
            set { SetProperty(ref _TaskProgress, value > 100 ? 100 : value); }
        }

        public string TaskElapsedTimeString
        {
            get
            {
                var t = _taskElapsed;
                return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";
            }
        }

        public int UserMode
        {
            get => _UserMode;
            set
            {
                SetProperty(ref _UserMode, value);
                OnPropertyChanged(nameof(UserMode));
                OnPropertyChanged(nameof(StartupOptionWindowTitle));
                OnPropertyChanged(nameof(StartupOptionDescription));
                OnPropertyChanged(nameof(SpPageEnabled_User));
                OnPropertyChanged(nameof(SpPageEnabled_Recipe));
                OnPropertyChanged(nameof(SpPageEnabled_Home));
                OnPropertyChanged(nameof(SpPageEnabled_Engineer));
                OnPropertyChanged(nameof(SpPageEnabled_Canvas));
                OnPropertyChanged(nameof(SpPageEnabled_Manual));
                OnPropertyChanged(nameof(SpPageEnabled_Afnalysis));
                OnPropertyChanged(nameof(SpPageEnabled_Log));
                OnPropertyChanged(nameof(SpPageEnabled_Errors));
                OnPropertyChanged(nameof(SpPageEnabled_Status));
                OnPropertyChanged(nameof(SpPageEnabled_Process));
                OnPropertyChanged(nameof(SpPageEnabled_DB));
                OnPropertyChanged(nameof(SpPageEnabled_SuperbCON));
            }
        }

        public LoginWindowViewModel LoginWindowVM
        {
            get => _LoginWindowVM;
            set { SetProperty(ref _LoginWindowVM, value); }
        }

        public bool SpPageEnabled_User { get => GetEnabledByUserMode("User btn"); }
        public bool SpPageEnabled_Recipe { get => GetEnabledByUserMode("Recipe btn"); }
        public bool SpPageEnabled_Home { get => GetEnabledByUserMode("Home btn"); }
        public bool SpPageEnabled_Engineer { get => GetEnabledByUserMode("Engineer btn"); }
        public bool SpPageEnabled_Canvas { get => GetEnabledByUserMode("Canvas btn"); }
        public bool SpPageEnabled_Manual { get => GetEnabledByUserMode("Manual btn"); }
        public bool SpPageEnabled_Afnalysis { get => GetEnabledByUserMode("Analysis btn"); }
        public bool SpPageEnabled_Log { get => GetEnabledByUserMode("Log btn"); }
        public bool SpPageEnabled_Errors { get => GetEnabledByUserMode("Errors btn"); }
        public bool SpPageEnabled_Status { get => GetEnabledByUserMode("Status btn"); }
        public bool SpPageEnabled_Process { get => GetEnabledByUserMode("Process Program btn"); }
        public bool SpPageEnabled_DB { get => GetEnabledByUserMode("DB btn"); }
        public bool SpPageEnabled_SuperbCON { get => GetEnabledByUserMode("SuperbCON btn"); }

        public bool SpPageVisible_User { get => GetVisibledByUserMode("User btn"); }
        public bool SpPageVisible_Recipe { get => GetVisibledByUserMode("Recipe btn"); }
        public bool SpPageVisible_Home { get => GetVisibledByUserMode("Home btn"); }
        public bool SpPageVisible_Engineer { get => GetVisibledByUserMode("Engineer btn"); }
        public bool SpPageVisible_Canvas { get => GetVisibledByUserMode("Canvas btn"); }
        public bool SpPageVisible_Manual { get => GetVisibledByUserMode("Manual btn"); }
        public bool SpPageVisible_Analysis { get => GetVisibledByUserMode("Analysis btn"); }
        public bool SpPageVisible_Log { get => GetVisibledByUserMode("Log btn"); }
        public bool SpPageVisible_Errors { get => GetVisibledByUserMode("Errors btn"); }
        public bool SpPageVisible_Status { get => GetVisibledByUserMode("Status btn"); }
        public bool SpPageVisible_Process { get => GetVisibledByUserMode("Process Program btn"); }
        public bool SpPageVisible_DB { get => GetVisibledByUserMode("DB btn"); }
        public bool SpPageVisible_SuperbCON { get => GetVisibledByUserMode("SuperbCON btn"); }

        public bool IsEngStageSubPageDeleteEnabled
        {
            get => _IsEngStageSubPageDeleteEnabled;
            set { SetProperty(ref _IsEngStageSubPageDeleteEnabled, value); }
        }

        public bool HasPointValidationError
        {
            get => _HasPointValidationError;
            set { SetProperty(ref _HasPointValidationError, value); }
        }

        public bool IsZAxisEnabled
        {
            get => _IsZAxisEnabled;
            set { SetProperty(ref _IsZAxisEnabled, value); }
        }

        public event Action<string> OnDxfCanvasesUpdated;

        public double AddtoChuckOffsetX { get => _AddtoChuckOffsetX; set { SetProperty(ref _AddtoChuckOffsetX, Math.Round(value, 3)); } }
        public double AddtoChuckOffsetY { get => _AddtoChuckOffsetY; set { SetProperty(ref _AddtoChuckOffsetY, Math.Round(value, 3)); } }
        public double LastAddtoChuckOffsetX { get => _lastAddtoChuckOffsetX; set { SetProperty(ref _lastAddtoChuckOffsetX, Math.Round(value, 3)); } }
        public double LastAddtoChuckOffsetY { get => _lastAddtoChuckOffsetY; set { SetProperty(ref _lastAddtoChuckOffsetY, Math.Round(value, 3)); } }

        public int DXF_Count_Max
        {
            get => _DXF_Count_Max;
            set { SetProperty(ref _DXF_Count_Max, value); }
        }

        public ObservableCollection<DxfCanvasUserControlModel> DXFControlList
        {
            get => _DXFControlList;
            set
            {
                SetProperty(ref _DXFControlList, value);
                SelectedDXFControl = _DXFControlList.LastOrDefault();
            }
        }

        public ObservableCollection<RecipeManager> RecipeManagerList
        {
            get => _RecipeManagerList;
            set { SetProperty(ref _RecipeManagerList, value); }
        }

        public RecipeManager CurrentRecipeManager => RecipeManagerList.FirstOrDefault();

        // 完整清單供 DXF 預覽以位置當索引；AUTO RUN 只使用啟用的加工行
        private List<RecipeManager> EnabledRecipeManagers => RecipeManagerList.Where(rm => rm.IsEnabled).ToList();

        public DxfCanvasUserControlModel SelectedDXFControl
        {
            get => _SelectedDXFControl;
            set
            {
                SetProperty(ref _SelectedDXFControl, value);
                if (_SelectedDXFControl != null && RecipeManagerList.Count > _SelectedDXFControl.Index)
                {
                    AddtoChuckOffsetX = RecipeManagerList[SelectedDXFControl.Index].ChuckOffsetX;
                    AddtoChuckOffsetY = RecipeManagerList[SelectedDXFControl.Index].ChuckOffsetY;
                    DXFSegmentsListItems = RecipeManagerList[SelectedDXFControl.Index].RecipeDxfPathInfos;
                }
            }
        }

        public AlertTowerControlModel AlertTowerUserControlModel
        {
            get => _AlertTowerUserControlModel;
            set { SetProperty(ref _AlertTowerUserControlModel, value); }
        }

        public ClockControlModel ClockControlModel
        {
            get => _ClockClockUserControlModel;
            set { SetProperty(ref _ClockClockUserControlModel, value); }
        }

        public MotionDashboardControlModel MotionDashboardViewModel
        {
            get => _MotionDashboardViewModel;
            set { SetProperty(ref _MotionDashboardViewModel, value); }
        }

        public ACS.SPiiPlusNET.Axis AxisX => MotionDashboardViewModel.AxisX;
        public ACS.SPiiPlusNET.Axis AxisY => MotionDashboardViewModel.AxisY;
        public ACS.SPiiPlusNET.Axis AxisZ => MotionDashboardViewModel.AxisZ;
        public ACS.SPiiPlusNET.Axis AxisR => MotionDashboardViewModel.AxisR;
        public ACS.SPiiPlusNET.Axis AxisT1 => MotionDashboardViewModel.AxisT1;
        public ACS.SPiiPlusNET.Axis AxisT2 => MotionDashboardViewModel.AxisT2;

        public LaserControlModel LaserControlVM
        {
            get => _LaserControlModule?.ControlVM;
        }

        public ILaserService CurrentLaser => _LaserControlModule?.CurrentLaser;

        public BeamViewUserControlModel BeamViewControlVM
        {
            get => _BeamViewControlVM;
            set
            {
                SetProperty(ref _BeamViewControlVM, value);
                OnPropertyChanged(nameof(BeamViewImageSource));
                OnPropertyChanged(nameof(BeamViewFileName));
                OnPropertyChanged(nameof(BeamViewFileDateTime));
            }
        }

        public WriteableBitmap BeamViewImageSource
        {
            get => _BeamViewControlVM?.BeamViewImageSource;
        }

        public string BeamViewFileName
        {
            get => _BeamViewControlVM?.ProfileImageName ?? string.Empty;
        }

        public string BeamViewFileDateTime
        {
            get
            {
                var path = _BeamViewControlVM?.DefaultProfileImagePath;
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    return File.GetLastWriteTime(path).ToString("yyyy/MM/dd HH:mm:ss");
                }

                return "N/A";
            }
        }

        public EnergyMaxUserControlModel EnergyMaxControlVM { get => _EnergyMaxModule?.ControlVM; }

        public LogMessageControlModel LogMessageControlModel
        {
            get => _LogMessageControlModel;
            set { SetProperty(ref _LogMessageControlModel, value); }
        }

        public RecipeManagePageModel RecipeManagePageVM
        {
            get => _RecipeManagePageModel;
            set
            {
                SetProperty(ref _RecipeManagePageModel, value);
                OnPropertyChanged(nameof(RecipeFileName));
            }
        }

        public RecipeTraceListModel RecipeTraceListModel
        {
            get => _RecipeTraceListModel;
            set { SetProperty(ref _RecipeTraceListModel, value); }
        }

        public RecipeEditorViewModel RecipeEditorVM
        {
            get => _RecipeEditorVM;
            set { SetProperty(ref _RecipeEditorVM, value); }
        }

        public string RecipeFileName
        {
            get => RecipeManagePageVM.LastRecipePath;
        }

        public double SpotLightPosX
        {
            get
            {
                if (null != MotionDashboardViewModel)
                {
                    return MotionDashboardViewModel.StagePosXValue;
                }
                else return 0;
            }
        }
        public double SpotLightPosY
        {
            get
            {
                if (null != MotionDashboardViewModel)
                {
                    return MotionDashboardViewModel.StagePosYValue;
                }
                else return 0;
            }
        }
        public string TempText { get => _TempText; set { SetProperty(ref _TempText, value); } }
        public int TabMainSelectedIndex
        {
            get => _TabMainSelectedIndex;
            set
            {
                SetProperty(ref _TabMainSelectedIndex, value);

                if (value == 0)
                    _LaserControlPollingTimer?.Start();
                else
                    _LaserControlPollingTimer?.Stop();
            }
        }

        public int TabEngSelectedIndex { get => _TabEngSelectedIndex; set { SetProperty(ref _TabEngSelectedIndex, value); } }
        public string DxfFilePath { get => _DxfFilePath; set { SetProperty(ref _DxfFilePath, value); } }
        public string DxfTempFilePath { get => _DxfTempFilePath; set { SetProperty(ref _DxfTempFilePath, value); } }



        private PageEnum _SelectedPage = PageEnum.Home;
        public PageEnum SelectedPage { get => _SelectedPage; set { SetProperty(ref _SelectedPage, value); } }

        private EngSubPageEnum _SelectedEngSubPage = EngSubPageEnum.MotionController;
        public EngSubPageEnum SelectedEngSubPage
        {
            get => _SelectedEngSubPage;
            set
            {
                SetProperty(ref _SelectedEngSubPage, value);
                UpdateCurrentEngSubPageViewModel();
            }
        }

        private bool[] _SelectedEngSubPageBools = new bool[System.Enum.GetValues(typeof(EngSubPageEnum)).Length];
        public bool GetSelectedEngSubPageBool(EngSubPageEnum page)
        {
            return _SelectedEngSubPageBools[(int)page];
        }

        private object _currentEngSubPageViewModel;
        public object CurrentEngSubPageViewModel
        {
            get => _currentEngSubPageViewModel;
            set { SetProperty(ref _currentEngSubPageViewModel, value); }
        }

        #endregion

        #region Commands

        public RelayCommand FlowControlAutoRunCommand { get; private set; }
        public RelayCommand FlowControlAutoRunCommand_Back { get; private set; }
        public RelayCommand FlowControlContinueCommand { get; private set; }
        public RelayCommand FlowControlStopCommand { get; private set; }
        public RelayCommand SaveLogFileCommand { get; private set; }
        public RelayCommand ChangePreViewCommand { get; private set; }
        public RelayCommand SaveParameterCommand { get; private set; }
        public RelayCommand SaveParameterAsCommand { get; private set; }
        public RelayCommand DeleteParameterCommand { get; private set; }
        public RelayCommand ApplyParameterCommand { get; private set; }
        public RelayCommand LaserMeasurementAutoCommand { get; private set; }
        public RelayCommand LaserProfileAutoCommand { get; private set; }
        public RelayCommand LaserContinueTriggerCommand { get; private set; }

        #endregion

        private void ToggleDO(int port, int bit) => _IOControlModule.ToggleDO(port, bit);

        private bool GetEnabledByUserMode(string item)
        {
            var auth = AuthorityByUserLevelDatas.FirstOrDefault(x => x.Item == item);
            if (auth == null) return false;
            switch (UserMode)
            {
                case 0: return auth.Admin;
                case 1: return auth.Engineer;
                default: return auth.Operator;
            }
        }

        private bool GetVisibledByUserMode(string item)
        {
            var auth = AuthorityByUserLevelDatas.FirstOrDefault(x => x.Item == item);
            if (auth == null) return false;
            return auth.Visible;
        }

        #region Serial Control

        private DispatcherTimer _serialPollingTimer;
        private SerialControlService _SerialControl = null;
        private SerialConfig _SerialConfig = new SerialConfig();
        private bool _IsSerialPolling = false;
        private bool _IsSerialControlOpend = false;
        private bool _IsNeedReconnect = true;
        private ObservableCollection<int> _SerialControlIDs = new ObservableCollection<int>();
        private ObservableCollection<SerialControlPaserModels> _SerialControlValues = new ObservableCollection<SerialControlPaserModels>();
        private ObservableCollection<SerialControlPaserModels> _LaserControlValues = new ObservableCollection<SerialControlPaserModels>();

        public SerialControlService SerialControlService 
        { 
            get => _SerialControl;
            set { SetProperty(ref _SerialControl, value); }
        }

        public SerialConfig SerialConfig
        {
            get => _SerialConfig;
            set { SetProperty(ref _SerialConfig, value); }
        }

        public bool IsSerialControlOpend
        {
            get => _IsSerialControlOpend;
            set { SetProperty(ref _IsSerialControlOpend, value); }
        }

        public bool IsNeedReconnect
        {
            get => _IsNeedReconnect;
            set { SetProperty(ref _IsNeedReconnect, value); }
        }

        public ObservableCollection<SerialControlPaserModels> SerialControlValues
        {
            get => _SerialControlValues;
            set { SetProperty(ref _SerialControlValues, value); }
        }

        public ObservableCollection<SerialControlPaserModels> LaserControlValues
        {
            get => _LaserControlValues;
            set { SetProperty(ref _LaserControlValues, value); }
        }

        private void serialDataReceivedHandler(object sender, byte[] e)
        {
            if (SerialConfig.PackageType == EnumPackageType.ModbusRTU)
            {
                /*
                [0] Slave Address
                [1] Function Code
                [2] Byte Count (N)
                [3..N+2] Data (N bytes)
                [N+3] CRC Low
                [N+4] CRC High
                 */
                int id = e[0];
                if (id < _SerialControlIDs.Min() || id > _SerialControlIDs.Max() || id < 1) return;
                List<double> valueList = new List<double>();
                if (id > 8)
                {
                    for (int i = 0; i + 1 < 2; i += 2)
                    {
                        int dataIndex = 3 + i;
                        ushort raw = (ushort)((e[dataIndex] << 8) | e[dataIndex + 1]);
                        double value = raw / 10.0; // Omron E5DC-8: 10倍縮放
                        valueList.Add(value);
                    }
                }
                else
                {
                    // 依據 Modbus RTU 格式，資料區段從第3個byte開始，長度為 dataBytes[2]（ByteCount）
                    int byteCount = e[2];
                    for (int i = 0; i + 1 < byteCount; i += 2)
                    {
                        int dataIndex = 3 + i;
                        ushort raw = (ushort)((e[dataIndex] << 8) | e[dataIndex + 1]);
                        double value = raw / 10.0; // Omron E5DC-8: 10倍縮放
                        valueList.Add(value);
                    }
                }
                string floatStr = $" < RTU [{id}] = {valueList[1]}";
                SerialControlValues[id - 1].Value = valueList[1];
            }
        }

        #endregion

        #region Motion Control

        private readonly IAcsApiAdapt _AcsApiAdapt;
        private readonly IAcsControllerService _AcsControllerService;
        private readonly IBufferControlService _BufferControlService;
        private readonly IMotionControlService _MotionControlService;
        private readonly IIOControlService _IOControlService;

        private MappingModel _MappingModel;
        private double _Mapping2D_StartX = 40.704;
        private double _Mapping2D_StartY = 140.340;
        private double _Mapping2D_PitchX = 15;
        private double _Mapping2D_PitchY = 15;
        private int _Mapping2D_CountX = 21;
        private int _Mapping2D_CountY = 21;

        private ObservableCollection<string> _Mapping2D_ZoneList = new ObservableCollection<string>();

        private int _Mapping2D_ZoneListSelectedIndex = -1;
        private int _Mapping2D_Current_Row = 0;
        private int _Mapping2D_Current_Col = 0;

        private bool _Mapping2D_MapStart_Act_CanPre = false;
        private bool _Mapping2D_MapStart_Act_CanAbort = false;
        private bool _Mapping2D_MapStart_Act_CanNext = false;
        private bool _HaltMapping2DProcess = false;

        private string _Mapping2D_Current_Msg = "";

        private ObservableCollection<MotionSettingModel> _MotionStatus = new ObservableCollection<MotionSettingModel>();
        
        private ObservableCollection<MotionPositionsModel> _MotionPositionData = new ObservableCollection<MotionPositionsModel>();
        private string _MotionToolLastMotion = string.Empty;
        public double Mapping2D_StartX
        {
            get => _Mapping2D_StartX;
            set { SetProperty(ref _Mapping2D_StartX, value); }
        }

        public double Mapping2D_StartY
        {
            get => _Mapping2D_StartY;
            set { SetProperty(ref _Mapping2D_StartY, value); }
        }

        public double Mapping2D_PitchX
        {
            get => _Mapping2D_PitchX;
            set { SetProperty(ref _Mapping2D_PitchX, value); }
        }

        public double Mapping2D_PitchY
        {
            get => _Mapping2D_PitchY;
            set { SetProperty(ref _Mapping2D_PitchY, value); }
        }

        public int Mapping2D_CountX
        {
            get => _Mapping2D_CountX;
            set { SetProperty(ref _Mapping2D_CountX, value); }
        }

        public int Mapping2D_CountY
        {
            get => _Mapping2D_CountY;
            set { SetProperty(ref _Mapping2D_CountY, value); }
        }

        public ObservableCollection<string> Mapping2D_ZoneList
        {
            get => _Mapping2D_ZoneList;
            set { SetProperty(ref _Mapping2D_ZoneList, value); }
        }

        public int Mapping2D_ZoneListSelectedIndex
        {
            get => _Mapping2D_ZoneListSelectedIndex;
            set { SetProperty(ref _Mapping2D_ZoneListSelectedIndex, value); }
        }

        public int Mapping2D_Current_Row
        {
            get => _Mapping2D_Current_Row;
            set { SetProperty(ref _Mapping2D_Current_Row, value); }
        }

        public int Mapping2D_Current_Col
        {
            get => _Mapping2D_Current_Col;
            set { SetProperty(ref _Mapping2D_Current_Col, value); }
        }

        public bool Mapping2D_MapStart_Act_CanPre
        {
            get => _Mapping2D_MapStart_Act_CanPre;
            set { SetProperty(ref _Mapping2D_MapStart_Act_CanPre, value); }
        }
        public bool Mapping2D_MapStart_Act_CanAbort
        {
            get => _Mapping2D_MapStart_Act_CanAbort;
            set { SetProperty(ref _Mapping2D_MapStart_Act_CanAbort, value); }
        }
        public bool Mapping2D_MapStart_Act_CanNext
        {
            get => _Mapping2D_MapStart_Act_CanNext;
            set { SetProperty(ref _Mapping2D_MapStart_Act_CanNext, value); }
        }
        public bool HaltMapping2DProcess
        {
            get => _HaltMapping2DProcess;
            set { SetProperty(ref _HaltMapping2DProcess, value); }
        }
        public string Mapping2D_Current_Msg
        {
            get => _Mapping2D_Current_Msg;
            set { SetProperty(ref _Mapping2D_Current_Msg, value); }
        }

        public ObservableCollection<MotionSettingModel> MotionStatus
        {
            get => _MotionStatus;
            set { SetProperty(ref _MotionStatus, value); }
        }

        public ObservableCollection<MotionPositionsModel> MotionPositionData
        {
            get => _MotionPositionData;
            set { SetProperty(ref _MotionPositionData, value); }
        }

        public string MotionToolLastMotion
        {
            get => _MotionToolLastMotion;
            set { SetProperty(ref _MotionToolLastMotion, value); }
        }

        public RelayCommand EngStageGoCommand { get; private set; }

        #endregion

        #region Digital IOControl

        private IOControlModule _IOControlModule;
        private string _IOCardName = "DemoDevice,BID#0";//"DemoDevice,BID#0";//"PCIE-1756H,BID#0";
        private int _IntervalTime = 100; // 預設輪詢間隔時間 ms
        private string _IOControlInputHeader = "DIGITAL INOUT";
        private string _IOControlOutputHeader = "DIGITAL OUTPUT";

        public int IntervalTime { get => _IntervalTime; set { SetProperty(ref _IntervalTime, value); } }

        public string IOCardName { get => _IOCardName; set { SetProperty(ref _IOCardName, value); } }

        public ObservableCollection<DioSettingModel> DIPorts => _IOControlModule?.DIPorts;
        public ObservableCollection<DioSettingModel> DOPorts => _IOControlModule?.DOPorts;
        public ObservableCollection<DioSettingModel> DIOFlags => _IOControlModule?.DIOFlags;


        public string IOControlInputHeader { get => _IOControlInputHeader; set { SetProperty(ref _IOControlInputHeader, value); } }
        public string IOControlOutputHeader { get => _IOControlOutputHeader; set { SetProperty(ref _IOControlOutputHeader, value); } }

        #endregion

        #region Vision

        private bool _UseSupprtLine = true;
        public bool UseSupprtLine
        {
            get => _UseSupprtLine;
            set
            {
                SetProperty(ref _UseSupprtLine, value);
                if (null != VisionControlVM) VisionControlVM.UseSupportLine = value;
            }
        }

        private double _VisionSharpness = 0.0;
        public double VisionSharpness
        {
            get => _VisionSharpness;
            set { SetProperty(ref _VisionSharpness, value); }
        }

        private int _VisionMouseX = 0;
        private int _VisionMouseY = 0;
        public int VisionMouseX
        {
            get => _VisionMouseX;
            set { SetProperty(ref _VisionMouseX, value); }
        }
        public int VisionMouseY
        {
            get => _VisionMouseY;
            set { SetProperty(ref _VisionMouseY, value); }
        }

        public VisionUserControlModel VisionControlVM
        {
            get => _VisionControlVM;
            set { SetProperty(ref _VisionControlVM, value); }
        }

        public bool IsVisionControlConnected => null != VisionControlVM && VisionControlVM.IsConnected;


        private bool _UseEagleView = false;
        public bool UseEagleView
        {
            get => _UseEagleView;
            set { SetProperty(ref _UseEagleView, value); }
        }

        private bool _UseBeamView = false;
        public bool UseBeamView
        {
            get => _UseBeamView;
            set { SetProperty(ref _UseBeamView, value); }
        }

        private bool _ViewLaserControl = false;
        public bool ViewLaserControl
        {
            get => _ViewLaserControl;
            set
            {
                SetProperty(ref _ViewLaserControl, value);
                OnPropertyChanged(nameof(ViewLaserMeasurement));
            }
        }

        private bool _ViewLaserMeasurement = true;
        public bool ViewLaserMeasurement
        {
            get => _ViewLaserMeasurement;
            set
            {
                SetProperty(ref _ViewLaserMeasurement, value);
                OnPropertyChanged(nameof(ViewLaserControl));
            }
        }

        public RealSenseControlModel RealSenseControlVM
        {
            get => _RealSenseControlVM;
            set { SetProperty(ref _RealSenseControlVM, value); }
        }

        public bool IsRealsenseConnected => null != RealSenseControlVM && RealSenseControlVM.IsConnected;

        public bool IsLightControlConnected => null != OPTLightControlModel && OPTLightControlModel.IsConnected;

        private string _LighControlIPAddress = "127.0.0.1";
        public string LighControlIPAddress { get => _LighControlIPAddress; set { SetProperty(ref _LighControlIPAddress, value); } }

        public OPTLightControlModel OPTLightControlModel
        {
            get => _OPTLightControlModel;
            set { SetProperty(ref _OPTLightControlModel, value); }
        }

        private int _LighControlChannelCount = 4;
        public int LighControlChannelCount { get => _LighControlChannelCount; set { SetProperty(ref _LighControlChannelCount, value); } }

        private int[] _LighControlValueDefault = new int[4] { 0, 0, 0, 0 };
        private int[] _LighControlValue = new int[4] { 0, 0, 0, 0 };
        public int LighControlValue_0 
        { 
            get => _LighControlValue[0]; 
            set 
            {
                if (_LighControlValue[0] != value)
                {
                    _LighControlValue[0] = value;
                    OnPropertyChanged(nameof(LighControlValue_0));
                    if (null != OPTLightControlModel && OPTLightControlModel.IsConnected)
                    {
                        OPTLightControlModel.SetLight(1, value);
                    }
                }
            } 
        }
        public int LighControlValue_1
        {
            get => _LighControlValue[1];
            set
            {
                if (_LighControlValue[1] != value)
                {
                    _LighControlValue[1] = value;
                    OnPropertyChanged(nameof(LighControlValue_1));
                    if (null != OPTLightControlModel && OPTLightControlModel.IsConnected)
                    {
                        OPTLightControlModel.SetLight(2, value);
                    }
                }
            }
        }
        public int LighControlValue_2
        {
            get => _LighControlValue[2];
            set
            {
                if (_LighControlValue[2] != value)
                {
                    _LighControlValue[2] = value;
                    OnPropertyChanged(nameof(LighControlValue_2));
                    if (null != OPTLightControlModel && OPTLightControlModel.IsConnected)
                    {
                        OPTLightControlModel.SetLight(3, value);
                    }
                }
            }
        }
        public int LighControlValue_3
        {
            get => _LighControlValue[3];
            set
            {
                if (_LighControlValue[3] != value)
                {
                    _LighControlValue[3] = value;
                    OnPropertyChanged(nameof(LighControlValue_3));
                    if (null != OPTLightControlModel && OPTLightControlModel.IsConnected)
                    {
                        OPTLightControlModel.SetLight(4, value);
                    }
                }
            }
        }

        #endregion

        #region SQLite

        private string _PathDat;// = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","superbcon.dat");
        
        private ObservableCollection<AccountModel> _AccountDatas = new ObservableCollection<AccountModel>();
        private ObservableCollection<AuthorityByUserLevelModel> _AuthorityByUserLevelDatas = new ObservableCollection<AuthorityByUserLevelModel>();
        private ObservableCollection<LCIGalvoControlModel> _LCIGalvoControlDatas = new ObservableCollection<LCIGalvoControlModel>();
        private ObservableCollection<LaserSettingModel> _LaserSettingDatas = new ObservableCollection<LaserSettingModel>();
        private ObservableCollection<PWMeasurementModel> _PWMeasurementDatas = new ObservableCollection<PWMeasurementModel>();
        private ObservableCollection<DioSettingModel> _DioSettingDatas = new ObservableCollection<DioSettingModel>();
        private ObservableCollection<ErrorListModel> _ErrorListDatas = new ObservableCollection<ErrorListModel>();
        private ObservableCollection<GaugeLimitModel> _GaugeLimitDatas = new ObservableCollection<GaugeLimitModel>();
        private ObservableCollection<MotionPositionsModel> _MotionPositionsDatas = new ObservableCollection<MotionPositionsModel>();
        private ObservableCollection<MotionSettingModel> _MotionSettingDatas = new ObservableCollection<MotionSettingModel>();
        private ObservableCollection<RecipeListModel> _RecipeListDatas = new ObservableCollection<RecipeListModel>();
        private ObservableCollection<StatisticsModel> _StatisticsDatas = new ObservableCollection<StatisticsModel>();
        public ObservableCollection<AccountModel> AccountDatas { get => _AccountDatas; set { SetProperty(ref _AccountDatas, value); } }
        public ObservableCollection<AuthorityByUserLevelModel> AuthorityByUserLevelDatas { get => _AuthorityByUserLevelDatas; set { SetProperty(ref _AuthorityByUserLevelDatas, value); } }
        public ObservableCollection<LCIGalvoControlModel> LCIGalvoControlDatas { get => _LCIGalvoControlDatas; set { SetProperty(ref _LCIGalvoControlDatas, value); } }
        public ObservableCollection<LaserSettingModel> LaserSettingDatas { get => _LaserSettingDatas; set { SetProperty(ref _LaserSettingDatas, value); } }

        public ObservableCollection<PWMeasurementModel> PWMeasurementDatas { get => _PWMeasurementDatas; set { SetProperty(ref _PWMeasurementDatas, value); } }
        public ObservableCollection<DioSettingModel> DioSettingDatas { get => _DioSettingDatas; set { SetProperty(ref _DioSettingDatas, value); } }
        public ObservableCollection<ErrorListModel> ErrorListDatas { get => _ErrorListDatas; set { SetProperty(ref _ErrorListDatas, value); } }
        public ObservableCollection<GaugeLimitModel> GaugeLimitDatas { get => _GaugeLimitDatas; set { SetProperty(ref _GaugeLimitDatas, value); } }
        public ObservableCollection<MotionPositionsModel> MotionPositionsDatas { get => _MotionPositionsDatas; set { SetProperty(ref _MotionPositionsDatas, value); } }
        public ObservableCollection<MotionSettingModel> MotionSettingDatas { get => _MotionSettingDatas; set { SetProperty(ref _MotionSettingDatas, value); } }
        public ObservableCollection<RecipeListModel> RecipeListDatas { get => _RecipeListDatas; set { SetProperty(ref _RecipeListDatas, value); } }
        public ObservableCollection<StatisticsModel> StatisticsDatas { get => _StatisticsDatas; set { SetProperty(ref _StatisticsDatas, value); } }

        private PWMeasurementModel _SelectedPWMeasurement;
        public PWMeasurementModel SelectedPWMeasurement
        {
            get => _SelectedPWMeasurement;
            set { SetProperty(ref _SelectedPWMeasurement, value); }
        }

        private MotionPositionsModel _SelectedMotionPosition;
        public MotionPositionsModel SelectedMotionPosition
        {
            get => _SelectedMotionPosition;
            set 
            { 
                SetProperty(ref _SelectedMotionPosition, value);
                OnPropertyChanged(nameof(SelectedMotionPositionType));
            }
        }

        public MotionPositionsModel MotionPosition_LaserOffset
        {
            get => MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
        }

        public MotionPositionsModel MotionPosition_CameraOffset
        {
            get => MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_CameraOffset");
        }

        public MotionPositionsModel XY_Pos_PrecitechOffset
        {
            get => MotionPositionsDatas.FirstOrDefault(x => x.Name == "XY_Pos_PrecitechOffset");
        }

        public int SelectedMotionPositionType
        {
            get
            {
                if (null == _SelectedMotionPosition) return 0;
                else return _SelectedMotionPosition.Type;
            }
            set
            {
                if (null != _SelectedMotionPosition)
                {
                    _SelectedMotionPosition.Type = value;
                }
                OnPropertyChanged(nameof(SelectedMotionPositionType));
            }
        }

        #endregion

        #region DXF

        private DxfCanvasUserControlModel _DXFVM;

        public DxfCanvasUserControlModel DXFVM
        {
            get => _DXFVM;
            set { SetProperty(ref _DXFVM, value); }
        }

        private ObservableCollection<DxfPathInfo> _DXFSegmentsListItems = new ObservableCollection<DxfPathInfo>();
        public ObservableCollection<DxfPathInfo> DXFSegmentsListItems
        {
            get => _DXFSegmentsListItems;
            set { SetProperty(ref _DXFSegmentsListItems, value); }
        }

        private DxfPathInfo _SelectedDXFSegment;
        public DxfPathInfo SelectedDXFSegment
        {
            get => _SelectedDXFSegment;
            set
            {
                try
                {
                    SetProperty(ref _SelectedDXFSegment, value);
                    DXFVM.UpdateDisplay(false, true);
                    if (null != _SelectedDXFSegment)
                    {
                        DXFVM.HighLightObject(_SelectedDXFSegment.Handle, Brushes.Yellow);
                        SelectedDXFSegmentName = _SelectedDXFSegment.SegmentName;
                        SelectedLaserControlItem = LaserSettingDatas.FirstOrDefault(
                            x => _SelectedDXFSegment.ControlParameter != null && x.Name.Contains(_SelectedDXFSegment.ControlParameter))?.Name 
                            ?? LaserSettingDatas.FirstOrDefault()?.Name;
                        SelectedLaserSettingItem = LaserSettingDatas.FirstOrDefault(x => x.Name == _SelectedDXFSegment.LaserParameter) ?? LaserSettingDatas.FirstOrDefault();
                        SelectedDXFSegmentOffsetX = _SelectedDXFSegment.Offset.X;
                        SelectedDXFSegmentOffsetY = _SelectedDXFSegment.Offset.Y;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"SelectedDXFSegment Exception:{ex.Message}");
                }
            }
        }

        private string _SelectedDXFSegmentName = string.Empty;
        public string SelectedDXFSegmentName { get => _SelectedDXFSegmentName; set { SetProperty(ref _SelectedDXFSegmentName, value); } }

        private double _SelectedDXFSegmentOffsetX = 0;
        private double _SelectedDXFSegmentOffsetY = 0;
        public double SelectedDXFSegmentOffsetX { get => _SelectedDXFSegmentOffsetX; set { SetProperty(ref _SelectedDXFSegmentOffsetX, value); } }
        public double SelectedDXFSegmentOffsetY { get => _SelectedDXFSegmentOffsetY; set { SetProperty(ref _SelectedDXFSegmentOffsetY, value); } }

        private string _SelectedLaserControlItem;
        public string SelectedLaserControlItem
        {
            get => _SelectedLaserControlItem;
            set { SetProperty(ref _SelectedLaserControlItem, value); }
        }
        private int _SelectedLaserControlIndex = 0;
        public int SelectedLaserControlIndex
        {
            get => _SelectedLaserControlIndex;
            set { SetProperty(ref _SelectedLaserControlIndex, value); }
        }

        private LaserSettingModel _SelectedLaserSettingItem;
        public LaserSettingModel SelectedLaserSettingItem
        {
            get => _SelectedLaserSettingItem;
            set { SetProperty(ref _SelectedLaserSettingItem, value); }
        }

        private double _LaserCurrentEnergy = 0.0;
        public double LaserCurrentEnergy
        {
            get => _LaserCurrentEnergy;
            set 
            { 
                SetProperty(ref _LaserCurrentEnergy, value);
                OnPropertyChanged(nameof(LaserCurrentAttenuator));
            }
        }

        public double LaserCurrentAttenuator
        {
            get => Math.Round(TransferLaserEnergyToAttenuator(LaserCurrentEnergy), 2);
        }

        private ObservableCollection<string> _RecipeList = new ObservableCollection<string>();
        public ObservableCollection<string> RecipeList
        {
            get => _RecipeList;
            set { SetProperty(ref _RecipeList, value); }
        }

        private string _SelectedRecipeItem;
        public string SelectedRecipeItem
        {
            get => _SelectedRecipeItem;
            set { SetProperty(ref _SelectedRecipeItem, value); }
        }

        private ObservableCollection<string> _PFCFileList = new ObservableCollection<string>();
        public ObservableCollection<string> PFCFileList
        {
            get => _PFCFileList;
            set { SetProperty(ref _PFCFileList, value); }
        }

        private string _SelectedPFCFileItem;
        public string SelectedPFCFileItem
        {
            get => _SelectedPFCFileItem;
            set
            {
                SetProperty(ref _SelectedPFCFileItem, value);
                LoadLaserSettingPFC(_SelectedPFCFileItem, 0);
            }
        }

        private string _PFCFileName = string.Empty;
        public string PFCFileName
        {
            get => _PFCFileName;
            set { SetProperty(ref _PFCFileName, value); }
        }

        public PlotModel PFCPlotModel { get; set; }

        public PlotModel PFCPlotModel_Home { get; set; }

        public LineSeries PFCSeries { get; set; }

        public LineSeries PFCSeries_Home { get; set; }

        private double _CurrentAttenValue = 0.0;
        public double CurrentAttenValue
        {
            get => _CurrentAttenValue;
            set { SetProperty(ref _CurrentAttenValue, value); }
        }

        private ObservableCollection<DataPoint> _PFCDataSeries = new ObservableCollection<DataPoint>();
        public ObservableCollection<DataPoint> PFCDataSeries
        {
            get => _PFCDataSeries;
            set { SetProperty(ref _PFCDataSeries, value); }
        }

        private ObservableCollection<DataPoint> _PFCDataSeries_Home = new ObservableCollection<DataPoint>();
        public ObservableCollection<DataPoint> PFCDataSeries_Home
        {
            get => _PFCDataSeries_Home;
            set { SetProperty(ref _PFCDataSeries_Home, value); }
        }

        public PlotModel PointSensorPlotModel { get; set; }
        public LineSeries PointSensorSeries { get; set; }

        #endregion

        #region Commands

        public RelayCommand ZoomInCommand { get; private set; }
        public RelayCommand ZoomOutCommand { get; private set; }
        public RelayCommand LoadCommand { get; private set; }
        public RelayCommand LoadDXFFileCommand { get; private set; }
        public RelayCommand SaveCommand { get; private set; }
        public RelayCommand ResetViewCommand { get; private set; }
        public RelayCommand SpotLightCommand { get; private set; }
        public RelayCommand IntersectionCommand { get; private set; }
        public RelayCommand SetACSAxesCommand { get; private set; }
        public RelayCommand GetACSPL_LCICommand { get; private set; }
        public RelayCommand SelectPageTypeCommand { get; private set; }
        public RelayCommand SelectEngPageTypeCommand { get; private set; }
        public RelayCommand LaserCommand { get; private set; }

        public RelayCommand AlertTowerTestCommand { get; private set; }

        public RelayCommand VisionLiveCommand { get; private set; }
        public RelayCommand VisionGrabCommand { get; private set; }
        public RelayCommand VisionStopCommand { get; private set; }
        public RelayCommand VisionZoomCommand { get; private set; }
        public RelayCommand VisionSaveCommand { get; private set; }
        public RelayCommand LightControlCommand { get; private set; }

        public RelayCommand DXF_Settings_SetToChuckCommand { get; private set; }
        public RelayCommand DXF_Settings_AddToChuckCommand { get; private set; }

        public RelayCommand Segment_Settings_SetCommand { get; private set; }
        public RelayCommand SaveDefaultCommand { get; private set; }

        public RelayCommand RemoteControlCommand { get; private set; }

        public RelayCommand EngStagePointCommand { get; private set; }

        public RelayCommand EngSubPageMotionCustomizeCommand { get; private set; }

        public RelayCommand Mapping2D_MapFuncCommand { get; private set; }
        public RelayCommand Mapping2D_MapStartCommand { get; private set; }
        public RelayCommand Mapping2D_MapStart_Act { get; private set; }

        #endregion
    }
}
