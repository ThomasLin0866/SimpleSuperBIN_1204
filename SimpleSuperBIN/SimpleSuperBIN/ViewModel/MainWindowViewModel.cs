using System.Windows;
using SimpleSuperBIN.Enum;
using SimpleSuperBIN.Interface;
using SimpleSuperBIN.Model.Manager;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;

using ACS.SPiiPlusNET;
using SimpleSuperBIN.Model.ACS;
using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperBIN.Model.IOControl;
using Win_SuperBBase_DLL.Model.Config;
using Win_ACSController_472.Model;
using System.Collections.ObjectModel;
using Win_SuperBBase_DLL.View;
using System.IO;

namespace SimpleSuperBIN.ViewModel
{
    public class MainWindowViewModel : NotifyObjectBase, IRecipient<LoginWindowMessage>, IRecipient<LASType>
    {
        public override string ModelName { get; set; } = "MainWindowViewModel";
        public AcsControllerService _acsControllerService;

        public MainWindowViewModel(IMessenger messenger)
        {
            _messenger = messenger;
            _messenger.Register<LoginWindowMessage>(this);
            _messenger.Register<LASType>(this);
            _messenger.Send($"MainWindowViewModel 55688");
            Initialize();
        }

        private bool IsSelectPP = false;

        public void Initialize()
        {
            ConfigSystemFile = new ConfigSystemFile(@"Files\superbcon.sys");
            ConfigDevFile = new ConfigDevFile(@"Files\superbcon.dev");
            ConfigDIOFile = new ConfigDIOFile(@"Files\superbcon.dio", DIO_Enum.Total);
            OnPropertyChanged("ConfigSystemFile.SystemDir.devSettingPool");

            if (IsSelectPP)
            {

            }
            else
            {
                Default_PP = new PointPositionData(ConfigSystemFile.SystemDir.pp_dir, ConfigSystemFile.DefaultProcedure.Default_PP);
            }

            MotionPositionData = new MotionPositionData(ConfigSystemFile.SystemDir.mpt_dir);

            LaserParameters = new ObservableCollection<LaserParameter>();
            LaserParameterRootItems = new ObservableCollection<TreeItemViewModel>();
            if (Directory.Exists(ConfigSystemFile.SystemDir.devSettingPool))
            {
                var parent1 = new TreeItemViewModel(ConfigSystemFile.SystemDir.devSettingPool);
                foreach (var file in Directory.GetFiles(ConfigSystemFile.SystemDir.devSettingPool, "*.las"))
                {
                    var tmp = new LaserParameter(file);
                    LaserParameters.Add(tmp);
                    var child1_1 = new TreeItemViewModel(Path.GetFileName(file));
                    parent1.Children.Add(child1_1);
                }
                parent1.IsExpanded = true;
                LaserParameterRootItems.Add(parent1);
                LaserParameterRootItemsSelectIndex = 0;
            }

            _LoginWindowViewModel = new LoginWindowViewModel(_messenger);

            Device_Init(Device_Init_Enum.Read_config);
            IOControl_0 = new IOControl_USB5862(_messenger, ConfigDevFile.DO0PORT0.dev_parameter.Split('/')[0]);
            IOControl_1 = new IOControl_USB5862(_messenger, ConfigDevFile.DO1PORT0.dev_parameter.Split('/')[0]);

            _acsControllerService = new AcsControllerService(_messenger);
            _acsControllerService.ConnectionStatusChanged += OnConnectionStatusChanged;
            MotionControlPanelModel = new MotionControlPanelModel(_messenger, _acsControllerService, _AxisSet, Default_PP, MotionPositionData);

            string[] ACSCSRV_parameters = ConfigDevFile.STAGECONTROL.dev_parameter.Split(';');
            string executePath = ACSCSRV_parameters[0];
            string ip_port = ACSCSRV_parameters[1];
            string ip = ip_port.Split(':')[0];
            string port = ip_port.Split(':')[1];
            string[] spMotorEnabled = ACSCSRV_parameters[2].Split(',');
            bool[] spMotorEnabledBooleans = spMotorEnabled.Select(s => !string.IsNullOrEmpty(s)).ToArray();

            if (!MotionControlPanelModel.ACSConnect(1, ip, int.Parse(port)))
            {
                //CanDisconnect = false;
                //CanConnect = true;
                MessageBox.Show("連線失敗！"); // 更好的做法是透過 Messenger 或狀態屬性通知 UI
            }
            else
            {
                //CanDisconnect = true;
                //CanConnect = false;
            }

            CanvasPageModel = new CanvasPageModel(Directory.GetCurrentDirectory());
        }

        public void Device_Init(Device_Init_Enum device_Init_section)
        {
            switch (device_Init_section)
            {
                case Device_Init_Enum.Read_config: default:
                    {
                        string[] ACSCSRV_parameters = ConfigDevFile.STAGECONTROL.dev_parameter.Split(';');
                        string[] spMotorEnabled = ACSCSRV_parameters[2].Split(',');
                        bool[] spMotorEnabledBooleans = spMotorEnabled.Select(s => !string.IsNullOrEmpty(s)).ToArray();
                        ObservableCollection<AxisData> AvailableAxes = new ObservableCollection<AxisData>();
                        for (int i = 0; i < spMotorEnabled.Length; i++)
                        {
                            if (!string.IsNullOrEmpty(spMotorEnabled[i]))
                            {
                                if (spMotorEnabled[i].Length >= 1)
                                {
                                    AvailableAxes.Add(new AxisData((Axis)i));
                                }
                            }
                        }
                        _AxisSet = AvailableAxes.ToArray();


                        break;
                    }
            }
        }

        #region Fields

        private string _Name = "MainWindowViewModel";
        private readonly IMessenger _messenger;

        private int _SelectedEngTypeIndex = 0;
        private int _LaserParameterRootItemsSelectIndex = 0;

        AxisDrive axisDrive;
        private AxisData[] _AxisSet = new AxisData[5] { new AxisData(), new AxisData(), new AxisData(), new AxisData(), new AxisData() };
        private MotionControlPanelModel _MotionControlPanelModel;
        private CanvasPageModel _CanvasPageModel;

        private IPageSelection _selectedPage;
        private bool _IsRedLightOn = false;
        private bool _IsYellowLightOn = false;
        private bool _IsGreenLightOn = false;

        private double _SpeedStage = 30;
        private double _StepStage = 1.000;

        private ConfigSystemFile ConfigSystemFile { get; set; }
        private ConfigDevFile ConfigDevFile { get; set; }
        private ConfigDIOFile ConfigDIOFile { get; set; }

        private PointPositionData Default_PP { get; set; }
        private MotionPositionData MotionPositionData { get; set; }

        private ObservableCollection<LaserParameter> LaserParameters { get; set; } = new ObservableCollection<LaserParameter>();
        public ObservableCollection<TreeItemViewModel> LaserParameterRootItems { get; private set; }
        public int LaserParameterRootItemsSelectIndex
        {
            get => _LaserParameterRootItemsSelectIndex;
            set
            {
                _LaserParameterRootItemsSelectIndex = value;
                OnPropertyChanged(nameof(LaserParameterRootItemsSelectIndex));
                OnPropertyChanged(nameof(CurLaserParameter));
            }
        }

        private int _CanvasParameterRootItemsSelectIndex = 0;
        public ObservableCollection<TreeItemViewModel> CanvasParameterRootItems { get; private set; }
        public int CanvasParameterRootItemsSelectIndex
        {
            get => _CanvasParameterRootItemsSelectIndex;
            set
            {
                _CanvasParameterRootItemsSelectIndex = value;
                OnPropertyChanged(nameof(CanvasParameterRootItemsSelectIndex));
                OnPropertyChanged(nameof(CurLaserParameter));
            }
        }

        public LASType CurLaserParameter { get => LaserParameters[LaserParameterRootItemsSelectIndex].LASData; }

        private IOControl_USB5862 IOControl_0 { get; set; }
        private IOControl_USB5862 IOControl_1 { get; set; }

        #endregion

        #region Properties

        public int SelectedEngTypeIndex { get => _SelectedEngTypeIndex; set { _SelectedEngTypeIndex = value; OnPropertyChanged(nameof(SelectedEngTypeIndex)); } }
        public double SpeedStage { get => _SpeedStage; set { _SpeedStage = value; OnPropertyChanged(nameof(SpeedStage)); } }
        public double StepStage { get => _StepStage; set { _StepStage = value; OnPropertyChanged(nameof(StepStage)); } }

        public IPageSelection SelectedPage
        {
            get { return _selectedPage; }
            set
            {
                if (_selectedPage == value) return;

                _selectedPage = value;

                //DisconnectCommunicationController();

                OnPropertyChanged(nameof(SelectedPage));
            }
        }

        public MotionControlPanelModel MotionControlPanelModel { get => _MotionControlPanelModel; set { _MotionControlPanelModel = value; OnPropertyChanged(nameof(MotionControlPanelModel)); } }

        public CanvasPageModel CanvasPageModel { get => _CanvasPageModel; set { _CanvasPageModel = value; OnPropertyChanged(nameof(CanvasPageModel)); } }

        public bool IsRedLightOn { get => _IsRedLightOn; set { _IsRedLightOn = value; OnPropertyChanged(nameof(IsRedLightOn)); } }
        public bool IsYellowLightOn { get => _IsYellowLightOn; set { _IsYellowLightOn = value; OnPropertyChanged(nameof(IsYellowLightOn)); } }
        public bool IsGreenLightOn { get => _IsGreenLightOn; set { _IsGreenLightOn = value; OnPropertyChanged(nameof(IsGreenLightOn)); } }

        #endregion

        #region Command

        private RelayCommand _onCloseApplicationCommand;
        public RelayCommand OnCloseApplicationCommand
        {
            get
            {
                return _onCloseApplicationCommand ?? (_onCloseApplicationCommand = new RelayCommand(o =>
                {
                    //CommunicationManager.Instance.DisconnectFromController();
                    ViewModelManager.Instance.DisposeAll();
                    try
                    {
                        if (Application.Current != null)
                        {
                            Application.Current.Shutdown();
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error during application shutdown: {ex.Message}");
                        if (Application.Current != null && Application.Current.MainWindow != null)
                        {
                            // Application.Current.MainWindow.Close();
                        }
                        else if (Application.Current != null)
                        {
                            Application.Current.Shutdown(-1);
                        }
                    }
                }, o => true));
            }
        }

        private LoginWindowViewModel _LoginWindowViewModel;
        private LoginWindow _LoginWindowInstance;
        private RelayCommand _LoginWindowCommand;
        public RelayCommand LoginWindowCommand
        {
            get
            {
                return _LoginWindowCommand ?? (_LoginWindowCommand = new RelayCommand(o =>
                {
                    if (_LoginWindowInstance == null || !_LoginWindowInstance.IsLoaded)
                    {
                        // 情況一：視窗從未建立，或者已建立但已關閉 (IsLoaded 會變為 false)
                        _LoginWindowInstance = new LoginWindow();
                        _LoginWindowInstance.DataContext = _LoginWindowViewModel;

                        // (可選) 為新視窗設定 DataContext (如果它需要 ViewModel)
                        // _motionShortCutWindowInstance.DataContext = new MotionShortCutViewModel(...);

                        // (重要) 訂閱 Closing 或 Closed 事件，以便在視窗關閉時重設 _motionShortCutWindowInstance
                        //_LoginWindowInstance.Closed += MotionShortCutWindow_Closed;
                        // 或者，如果您希望在關閉時可以取消 (例如提示儲存)，則使用 Closing 事件
                        // _motionShortCutWindowInstance.Closing += MotionShortCutWindow_Closing;

                        _LoginWindowInstance.Owner = System.Windows.Application.Current?.MainWindow; // 設定擁有者視窗 (可選，但良好實踐)
                        _LoginWindowInstance.WindowStartupLocation = WindowStartupLocation.CenterOwner; // 例如，在擁有者中心啟動

                        bool? dialogResult = _LoginWindowInstance.ShowDialog(); 
                        if (dialogResult == true)
                        {
                            // 使用者點擊了 OK 或類似的按鈕
                            Console.WriteLine("MotionShortcut 視窗已關閉，結果為 OK。");
                        }
                        else
                        {
                            // 使用者點擊了 Cancel、關閉按鈕 (X)，或按下了 Esc
                            Console.WriteLine("MotionShortcut 視窗已被取消或關閉。");
                        }
                        _LoginWindowInstance = null;
                    }
                    else
                    {
                        // 情況二：視窗已存在且已載入 (可能被最小化或在其他視窗後面)
                        if (_LoginWindowInstance.WindowState == WindowState.Minimized)
                        {
                            _LoginWindowInstance.WindowState = WindowState.Normal; // 還原視窗
                        }
                        _LoginWindowInstance.Activate(); // 將視窗帶到前景並給予焦點
                                                         // 如果您希望每次點擊都重新顯示，即使它已經可見且未最小化，Activate() 就足夠了。
                                                         // 如果您只想在它不可見時才 Show()，則需要更複雜的判斷。
                    }
                }, o => true));
            }
        }

        private RelayCommand _selectPageTypeCommand;
        public RelayCommand SelectPageTypeCommand
        {
            get
            {
                return _selectPageTypeCommand ?? (_selectPageTypeCommand = new RelayCommand(o =>
                {
                    if (o is PageType pageType)
                    {
                        _messenger?.Send($"{pageType}");
                    }

                }, o => true));
            }
        }

        private RelayCommand _SelectEngTypeCommand;
        public RelayCommand SelectEngTypeCommand
        {
            get
            {
                return _SelectEngTypeCommand ?? (_SelectEngTypeCommand = new RelayCommand(o =>
                {
                    if (o is SubPageType subPageType)
                    {
                        switch (subPageType)
                        {
                            case SubPageType.MotionController:
                                {
                                    SelectedEngTypeIndex = 0;
                                    break;
                                }
                            case SubPageType.Camera:
                                {
                                    SelectedEngTypeIndex = 1;
                                    break;
                                }
                            case SubPageType.Laser:
                                {
                                    SelectedEngTypeIndex = 2;
                                    break;
                                }
                            case SubPageType.Canvas:
                                {
                                    SelectedEngTypeIndex = 3;
                                    break;
                                }
                        }
                        _messenger?.Send($"{subPageType}");
                    }

                }, o => true));
            }
        }

        #endregion

        public void Receive(LoginWindowMessage loginWindowMessage)
        {
            if(loginWindowMessage._Action == "Close")
            {
                if (_LoginWindowInstance != null)
                {
                    // 根據訊息內容決定視窗的 DialogResult (如果適用)
                    // if (_loginWindowInstance.IsModal) // 如果是用 ShowDialog() 開啟的
                    // {
                    //     _loginWindowInstance.DialogResult = message.LoginSuccess;
                    // }

                    _LoginWindowInstance.Close(); // 關閉視窗
                    _LoginWindowInstance = null;  // 清除引用
                }
            }
            else if (loginWindowMessage._Action == "Open")
            {
                if (_LoginWindowInstance != null)
                {
                    _LoginWindowInstance.Activate();
                    return;
                }
                _LoginWindowInstance = new LoginWindow();
                _LoginWindowInstance.DataContext = _LoginWindowViewModel;
                _LoginWindowInstance.ShowDialog();
            }
        }

        public void Receive(LASType lASType)
        {
            if (string.IsNullOrEmpty(lASType.HarmonicsModulePosition) || LaserParameterRootItems == null)
            {
                return;
            }
            for (int i = 0; i < LaserParameterRootItems[0].Children.Count; i++)
            {
                if (LaserParameterRootItems[0].Children[i].ModelName.Equals(lASType.HarmonicsModulePosition, StringComparison.OrdinalIgnoreCase))
                {
                    LaserParameterRootItemsSelectIndex = i;
                    return;
                }
            }
        }

        private void OnConnectionStatusChanged(object sender, bool newIsConnectedStatus)
        {
            MotionControlPanelModel.IsConnected = newIsConnectedStatus;
            if (newIsConnectedStatus)
            {
            }
            else
            {
            }
        }

        protected void Dispose(bool disposing) // 覆寫基底類別的 abstract 方法
        {
            // 在呼叫 base.Dispose 之前檢查此類別的 disposed 狀態是個好習慣，
            // 雖然基類也會檢查 _disposedValue，但這裡可以多一層保護或特定邏輯。
            // if (this._localDisposedFlag) return; // 如果您在衍生類別也維護一個旗標

            if (disposing)
            {
                // TODO: 釋放 MainWindowViewModel 的受控資源。
                // 例如：停止您的 DispatcherTimer，解除事件訂閱等
                // StopTimer(); // 如果 ClockControlModel 的 StopTimer 在這裡呼叫
            }
            // TODO: 釋放 MainWindowViewModel 的非受控資源 (如果有的話)。

            // this._localDisposedFlag = true;

            // **務必呼叫基底類別的 Dispose(bool disposing) 方法**
            // 以確保基底類別的資源也能被釋放，並且基類的 _disposedValue 會被設定。
            base.Dispose(disposing);
        }
    }
}
