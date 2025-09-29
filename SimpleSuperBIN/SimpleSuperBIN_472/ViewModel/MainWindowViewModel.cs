using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Win_DXFConverter_DLL.ViewModel;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;
using Win_DXFConverter_DLL.Model.Converter;
using SimpleSuperBIN_DLL.Enum;
using System.Drawing.Printing;
using SimpleSuperBIN_472.ViewModel.ControlModel;
using Win_VisionControl_DLL.ViewModel;
using System.Windows.Media.Media3D;
using Win_LaserControl.ViewModel;
using Win_LaserControl.View;
using Win_SuperBBase_472.ViewModel;
using CommunityToolkit.Mvvm.Messaging;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperBIN_472.ViewModel
{
    public class MainWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "MainWindowViewModel";

        public MainWindowViewModel(IMessenger messenger, LogMessageControlModel logMessageControlModel)
        {
            _Messenger = messenger;
            LogMessageControlModel = logMessageControlModel;
            LogMessageControlModel.UpdateMode = LogListUpdateMode.InsertAtTop;

            InitializeCommands();

            DXFVM = new DxfCanvasUserControlModel();
            DXFVM.ControlWidth = 320;
            DXFVM.ControlHeight = 180;
            DXFVM.PropertyChanged += DXFVM_PropertyChanged;

            AlertTowerUserControlModel = new AlertTowerControlModel(_Messenger);
            AlertTowerUserControlModel.StateCode = 0; // 初始狀態

            VisionControlVM = new VisionUserControlModel();
            VisionControlVM.PropertyChanged += VisionControlVM_PropertyChanged; 
            VisionControlVM.Connect();

            MotionControlVM = new MotionControlPanelModel();
            LaserControlVM = new LaserControlModel();

            ClockControlModel = new ClockControlModel();
            ClockControlModel.Initial();

            _Messenger?.Send(new LogMessage(LogSource.SYS, "程式啟動初始化", "初始化MainWindowViewModel", "DONE"));
        }

        private void VisionControlVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case "IsConnected":
                    // 連線狀態改變時的處理
                    if (VisionControlVM.IsConnected)
                    {
                        VisionControlVM.Grab();
                        AlertTowerUserControlModel.StateCode = 1;
                    }
                    else
                    {
                        Task.Run(() =>
                        {
                            AlertTowerUserControlModel.StateCode = 4;
                        });
                    }
                    break;
            }
        }

        private double _VisionZoom = 1.0;
        public double VisionZoom
        {
            get => _VisionZoom;
            set
            {
                if (_VisionZoom != value)
                {
                    _VisionZoom = value;
                    OnPropertyChanged(nameof(VisionZoom));
                }
            }
        }

        private void InitializeCommands()
        {
            ZoomInCommand = new RelayCommand(_ => DXFVM.ZoomAtCenter(1.1));
            ZoomOutCommand = new RelayCommand(_ => DXFVM.ZoomAtCenter(1 / 1.1));
            LoadCommand = new RelayCommand(_ => DXFVM.LoadDxfFile());
            LoadDXFFileCommand = new RelayCommand(_ => LoadDXFFile());
            SaveCommand = new RelayCommand(_ => DXFVM.SaveDxfFile());
            ResetViewCommand = new RelayCommand(_ => DXFVM.ResetView());
            SpotLightCommand = new RelayCommand(_ => { DXFVM.IsUseSpotLight = true; DXFVM.SpotLightPosX = SpotLightPosX; DXFVM.SpotLightPosY = SpotLightPosY; });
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
            AlertTowerTestCommand = new RelayCommand(_ =>
            {
                Task.Run(() =>
                {
                    // 測試 Alert Tower 狀態變化
                    var states = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
                    foreach (var state in states)
                    {
                        AlertTowerUserControlModel.StateCode = state;
                        System.Threading.Thread.Sleep(1000); // 暫停半秒以觀察變化
                    }
                });
            });
            VisionLiveCommand = new RelayCommand(_ => VisionControlVM.StartAcquisition());
            VisionGrabCommand = new RelayCommand(_ =>
            {
                VisionControlVM.Grab();
            }
            );
            VisionStopCommand = new RelayCommand(_ => VisionControlVM.StopAcquisition());
            VisionZoomCommand = new RelayCommand(_ =>
            {
                if (_ is string direction)
                {
                    if (direction == "In")
                        VisionZoom *= 1.1;
                    else if (direction == "Out")
                        VisionZoom /= 1.1;
                }
            });
            VisionSaveCommand = new RelayCommand(_ =>
            {
                VisionControlVM.SaveImage($"{AppDomain.CurrentDomain.BaseDirectory}Image-{DateTime.Now.ToString("yyyy-MM-dd hhmmss")}.png");    
            });

            _Messenger?.Send(new LogMessage(LogSource.SYS, "程式啟動初始化", "註冊Commands事件", "DONE"));
        }

        private void DXFVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            OnPropertyChanged(e.PropertyName);
        }

        #region Fields

        private readonly IMessenger _Messenger;
        private DxfCanvasUserControlModel _DXFVM;
        private int _SpotLightPosX = 0;
        private int _SpotLightPosY = 0;
        private string _TempText = string.Empty;
        private int _TabMainSelectedIndex = 0;
        private string _DxfFilePath = "";
        private AlertTowerControlModel _AlertTowerUserControlModel;
        private ClockControlModel _ClockClockUserControlModel = new ClockControlModel();
        private VisionUserControlModel _VisionControlVM;
        private MotionControlPanelModel _MotionControlVM;
        private LaserControlModel _LaserControlVM;
        private LogMessageControlModel _LogMessageControlModel;

        #endregion

        #region Properties

        public AlertTowerControlModel AlertTowerUserControlModel
        {
            get => _AlertTowerUserControlModel;
            set
            {
                _AlertTowerUserControlModel = value;
                OnPropertyChanged(nameof(AlertTowerUserControlModel));
            }
        }

        public ClockControlModel ClockControlModel
        {
            get => _ClockClockUserControlModel;
            set
            {
                _ClockClockUserControlModel = value;
                OnPropertyChanged(nameof(ClockControlModel));
            }
        }

        public DxfCanvasUserControlModel DXFVM
        {
            get => _DXFVM;
            set
            {
                _DXFVM = value;
                OnPropertyChanged(nameof(DXFVM));
            }
        }

        public VisionUserControlModel VisionControlVM
        {
            get => _VisionControlVM;
            set
            {
                _VisionControlVM = value;
                OnPropertyChanged(nameof(VisionControlVM));
            }
        }

        public MotionControlPanelModel MotionControlVM
        {
            get => _MotionControlVM;
            set
            {
                _MotionControlVM = value;
                OnPropertyChanged(nameof(MotionControlPanelModel));
            }
        }

        public LaserControlModel LaserControlVM
        {
            get => _LaserControlVM;
            set
            {
                _LaserControlVM = value;
                OnPropertyChanged(nameof(LaserControlVM));
            }
        }

        public LogMessageControlModel LogMessageControlModel
        {
            get => _LogMessageControlModel;
            set
            {
                _LogMessageControlModel = value;
                OnPropertyChanged(nameof(LogMessageControlModel));
            }
        }

        public int SpotLightPosX { get => _SpotLightPosX; set { _SpotLightPosX = value; OnPropertyChanged(nameof(SpotLightPosX)); } }
        public int SpotLightPosY { get => _SpotLightPosY; set { _SpotLightPosY = value; OnPropertyChanged(nameof(SpotLightPosY)); } }
        public string TempText { get => _TempText; set { _TempText = value; OnPropertyChanged(nameof(TempText)); } }
        public int TabMainSelectedIndex { get => _TabMainSelectedIndex; set { _TabMainSelectedIndex = value; OnPropertyChanged(nameof(TabMainSelectedIndex)); } }

        public string DxfFilePath { get => _DxfFilePath; set { _DxfFilePath = value; OnPropertyChanged(nameof(DxfFilePath)); } }

        private void SelectPageType(PageEnum pageEnum)
        {
            switch (pageEnum)
            {
                case PageEnum.Home:
                    TabMainSelectedIndex = 0;
                    break;
                case PageEnum.Engineer:
                    TabMainSelectedIndex = 1;
                    break;
                case PageEnum.Canvas:
                    TabMainSelectedIndex = 2;
                    break;
            }
        }

        private PageEnum _SelectedPage = PageEnum.Home;
        public PageEnum SelectedPage { get => _SelectedPage; set { _SelectedPage = value; OnPropertyChanged(nameof(SelectedPage)); } }

        private EngSubPageEnum _SelectedEngSubPage = EngSubPageEnum.MotionController;
        public EngSubPageEnum SelectedEngSubPage 
        { 
            get => _SelectedEngSubPage; 
            set 
            { 
                _SelectedEngSubPage = value; 
                OnPropertyChanged(nameof(SelectedEngSubPage));
                UpdateCurrentEngSubPageViewModel();
            }
        }

        private bool[] _SelectedEngSubPageBools = new bool[Enum.GetValues(typeof(EngSubPageEnum)).Length];
        public bool GetSelectedEngSubPageBool(EngSubPageEnum page)
        {
            return _SelectedEngSubPageBools[(int)page];
        }

        public bool EngSubPageMotionController
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.MotionController);
            set
            {
                _SelectedEngSubPageBools[0] = value;
                SelectedEngSubPage = EngSubPageEnum.MotionController;
            }
        }

        public bool EngSubPageVision
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.Vision);
            set
            {
                _SelectedEngSubPageBools[1] = value;
                SelectedEngSubPage = EngSubPageEnum.Vision;
            }
        }

        public bool EngSubPageLaser
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.Laser);
            set
            {
                _SelectedEngSubPageBools[2] = value;
                SelectedEngSubPage = EngSubPageEnum.Laser;
            }
        }

        public bool EngSubPagePointSensor
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.PointSensor);
            set
            {
                _SelectedEngSubPageBools[3] = value;
                SelectedEngSubPage = EngSubPageEnum.PointSensor;
            }
        }

        public bool EngSubPageLCIGalvo
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.LCIGalvo);
            set
            {
                _SelectedEngSubPageBools[4] = value;
                SelectedEngSubPage = EngSubPageEnum.LCIGalvo;
            }
        }

        public bool EngSubPageDIO
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.DIO);
            set
            {
                _SelectedEngSubPageBools[5] = value;
                SelectedEngSubPage = EngSubPageEnum.DIO;
            }
        }

        public bool EngSubPage2DMapping
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.Mappting2D);
            set
            {
                _SelectedEngSubPageBools[6] = value;
                SelectedEngSubPage = EngSubPageEnum.Mappting2D;
            }
        }

        public bool EngSubPageSystem
        {
            get => GetSelectedEngSubPageBool(EngSubPageEnum.System);
            set
            {
                _SelectedEngSubPageBools[7] = value;
                SelectedEngSubPage = EngSubPageEnum.System;
            }
        }

        private object _currentEngSubPageViewModel;
        public object CurrentEngSubPageViewModel
        {
            get => _currentEngSubPageViewModel;
            set
            {
                _currentEngSubPageViewModel = value;
                OnPropertyChanged(nameof(CurrentEngSubPageViewModel));
            }
        }

        private void UpdateCurrentEngSubPageViewModel()
        {
            switch (SelectedEngSubPage)
            {
                case EngSubPageEnum.MotionController:
                    CurrentEngSubPageViewModel = MotionControlVM;
                    break;
                case EngSubPageEnum.Vision:
                    CurrentEngSubPageViewModel = VisionControlVM;
                    break;
                case EngSubPageEnum.Laser:
                    CurrentEngSubPageViewModel = LaserControlVM;
                    break;
                // 其他子頁面...
                default:
                    CurrentEngSubPageViewModel = null;
                    break;
            }
        }

        private void LoadDXFFile()
        {
            DXFVM.DrawThick = 0.1;
            DXFVM.LoadDxfFile();
            DxfFilePath = DXFVM.PathDXFFile;
        }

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

        public RelayCommand LaserCommand { get; private set; }

        public RelayCommand AlertTowerTestCommand { get; private set; }

        public RelayCommand VisionLiveCommand { get; private set; }
        public RelayCommand VisionGrabCommand { get; private set; }
        public RelayCommand VisionStopCommand { get; private set; }
        public RelayCommand VisionZoomCommand { get; private set; }
        public RelayCommand VisionSaveCommand { get; private set; }

        #endregion
    }
}
