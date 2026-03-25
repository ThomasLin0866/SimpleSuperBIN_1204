using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using IxMilia.Dxf;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using SimpleSuperbIN_472.FlowControl;
using SimpleSuperbIN_472.Model;
using SimpleSuperbIN_472.View;
using SimpleSuperbIN_472.ViewModel.ControlModel;
using SimpleSuperbIN_DLL.Enum;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection.Emit;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Win_ACSController_472.Model;
using Win_ACSController_472.ViewModel.ControlModel;
using Win_BeamView_DLL.Model;
using Win_BeamView_DLL.ViewModel.ControlModel;
using Win_DXFConverter_DLL.Model.Converter;
using Win_DXFConverter_DLL.ViewModel;
using Win_EnergyMax_DLL.Model;
using Win_EnergyMax_DLL.ViewModel.ControlModel;
using Win_IOController_DLL.Enum;
using Win_IOController_DLL.Event;
using Win_IOController_DLL.Interface;
using Win_IOController_DLL.Model;
using Win_IOController_DLL.Model.IOControl;
using Win_LaserControl.ViewModel;
using Win_LaserControl_DLL.Model;
using Win_RealSense_DLL.Model;
using Win_RealSense_DLL.ViewModel;
using Win_RemoteControl_DLL.Model;
using Win_SerialControl_DLL.Enum;
using Win_SerialControl_DLL.Model;
using Win_SerialControl_DLL.Service;
using Win_SuperBBase_472.View;
using Win_SuperBBase_472.ViewModel;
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
        private Brush _Background = Brushes.Transparent;
        public Brush Background
        {
            get => _Background;
            set
            {
                _Background = value;
                OnPropertyChanged(nameof(Background));
            }
        }

        public MainWindowViewModel(IMessenger messenger, LogMessageControlModel logMessageControlModel)
        {
            _Messenger = messenger;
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

            LogMessageControlModel = logMessageControlModel;
            LogMessageControlModel.UpdateMode = LogListUpdateMode.InsertAtTop;

            _FlowControl = new TaskFlowControl(messenger);
            Task.Run(() =>
            {
                _FlowControl.StartAsync(FlowControlToken).ConfigureAwait(false);
                _FlowControlAbort = false;
            });
            //Task.Run(() => { _FlowControl.StartAsync(FlowControlToken); _FlowControlAbort = false; });
            DispatcherTimer busySyncTimer = new DispatcherTimer();
            busySyncTimer.Interval = TimeSpan.FromMilliseconds(100);
            busySyncTimer.Tick += (s, e) => 
            {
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
            busySyncTimer.Start();

            InitializeSQLite();
            InitializeCommands();
            InitializeIOControls();
            InitializeMotionControls();
            InitializeVisionControls();
            InitializeSerialControls();
            InitializeRemoteControls();
            InitializeDXFControls();
            InitializeLaserControls();

            RecipeManagePageVM = new RecipeManagePageModel(_Messenger, LaserSettingDatas);
            RecipeManagePageVM.PropertyChanged += RecipeManagePageVM_PropertyChanged;
            RecipeManagePageVM.LCM = LaserControlVM;

            LoginWindowVM = new LoginWindowViewModel(_Messenger);
            LoginWindowVM.AccountDatas = AccountDatas;

            var ctx = new Recipes.RecipeRuntimeContext();
            ctx.Acs = _AcsControllerService;
            ctx.Laser = LaserControlVM.CurrentLaser;
            ctx.IOControl = _IOControl;
            ctx.BeamView = BeamViewControlVM.BeamViewAdapter;
            ctx.EnergyMax = EnergyMaxControlVM.EnergyMaxAdapter;
            ctx.AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0;
            ctx.AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1;
            //ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort;
            //ctx.PathProvider = pathProvider;
            RecipeEditorVM = new RecipeEditorViewModel(_Messenger, ctx);

            ClockControlModel = new ClockControlModel();
            ClockControlModel.Initial();

            Mapping2D_ZoneList = new ObservableCollection<string>()
            {
                "Null",
                "Zone Camera - Stage",
                "Zone Laser - Camera"
            };
            Mapping2D_ZoneListSelectedIndex = 0;

            RecipeList = new ObservableCollection<string>();
            string recipesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","Recipes");
            if (System.IO.Directory.Exists(recipesDir))
            {
                var files = System.IO.Directory.GetFiles(recipesDir, "*.rcp");
                foreach (var file in files)
                {
                    string fileName = System.IO.Path.GetFileNameWithoutExtension(file);
                    RecipeList.Add(fileName);
                }
            }
            else
            {
                // 資料夾不存在可選擇建立或提示
            }
            SelectedRecipeItem = RecipeList.Count > 0 ? RecipeList[0] : string.Empty;

            PFCFileList.Clear();
            string supportDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports");
            if (System.IO.Directory.Exists(supportDir))
            {
                var files = System.IO.Directory.GetFiles(supportDir, "*.pfc");
                foreach (var file in files)
                {
                    string fileName = System.IO.Path.GetFileName(file);
                    PFCFileList.Add(fileName);
                }
            }
            else
            {
                // 資料夾不存在可選擇建立或提示
            }

            //var brush = (SolidColorBrush)Application.Current.FindResource("BrushWhite");
            //var oxyColorWhite = OxyColor.FromArgb(
            //    brush.Color.A,
            //    brush.Color.R,
            //    brush.Color.G,
            //    brush.Color.B
            //);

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
                SelectedPFCFileItem = PFCFileList.FirstOrDefault(x=> x.Contains("532"));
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

            StatusAlertWindowVM = new StatusAlertWindowViewModel(_Messenger);
            StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
            StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
            StatusAlertWindowVM.ButtonType = 1;

            ErrorCodeAlertWindowVM = new ErrorCodeAlertWindowViewModel(_Messenger);
            ErrorCodeAlertWindowVM.Left = 24;// ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
            ErrorCodeAlertWindowVM.Top = 24;// ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
            ErrorCodeAlertWindowVM.ButtonType = 1;

            RunInitializeRecipe();

            _CheckMachineStatusTimer = new DispatcherTimer();
            _CheckMachineStatusTimer.Interval = TimeSpan.FromMilliseconds(100);
            _CheckMachineStatusTimer.Tick += async (s, e) =>
            {
                if (!_Disposed)
                    await CheckStatus();
            };
            _CheckMachineStatusTimer.Start();

            _taskTimer = new DispatcherTimer();
            _taskTimer.Interval = TimeSpan.FromMilliseconds(50);
            _taskTimer.Tick += (s, e) =>
            {
                if (_taskStartTime.HasValue && _FlowControl.IsBusy)
                {
                    _taskElapsed = DateTime.Now - _taskStartTime.Value;
                    OnPropertyChanged(nameof(TaskElapsedTimeString));
                }
            };

            _Messenger?.Send(new LogMessage(LogSource.SYS, "程式啟動初始化", "初始化MainWindowViewModel", "DONE"));
        }

        private void RecipeManagePageVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "DXFVM")
            {
                DXFVM.AllParsedModels = RecipeManagePageVM.DXFVM.AllParsedModels;
                DXFVM.UpdateDisplay(false, true);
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
            }
            if (e.PropertyName == nameof(RecipeManagePageVM.GeneratedRecipeManagers))
            {
                RecipeManagerList.Clear();
                foreach (var rm in RecipeManagePageVM.GeneratedRecipeManagers)
                    RecipeManagerList.Add(rm);

                // 如果你 UI 還需要 DXFSegmentsListItems（列表顯示），可以展平
                DXFSegmentsListItems = new ObservableCollection<DxfPathInfo>(
                    RecipeManagerList.SelectMany(rm => rm.RecipeDxfPathInfos));
                return;
            }
        }

        public new void Dispose()
        {
            _Disposed = true;
            _Messenger?.Send(new LogMessage(LogSource.SYS, "程式關閉", "程式關閉", "Dispose"));

            if (UseEagleView)
            {
                if (_RealSenseControlVM.IsConnected)
                {
                    _RealSenseControlVM.Disconnect();
                    _RealSenseControlVM.Dispose();
                }
            }

            _flowControlCts.Cancel();
            _FlowControl.Stop();

            if (_RemoteControlPollingTimer != null)
            {
                _RemoteControlPollingTimer.Stop();
                _RemoteControlPollingTimer = null;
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

            if (OPTLightControlModel.IsConnected)
            {
                OPTLightControlModel.Disconnect();
            }

            if (VisionControlVM.IsConnected)
            {
                VisionControlVM.Disconnect();
            }

            if (UseEagleView && RealSenseControlVM.IsConnected)
            {
                RealSenseControlVM.Disconnect();
            }

            if (_LaserControlPollingTimer != null)
            {
                _LaserControlPollingTimer.Stop();
                _LaserControlPollingTimer = null;
            }

            base.Dispose();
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
                            IOManager.Get("PCIE-1756H").DoSetBit(0, 0, 1);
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
                if(_ is EngSubPageEnum page)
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
                        System.Threading.Thread.Sleep(1000); // 暫停半秒以觀察變化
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
                    string errorMsg = string.Empty;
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

            DXF_Settings_SetToChuckCommand = new RelayCommand(_=>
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

                #region Render DXF Canvas to Bitmap

                #endregion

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
                            _RCMModel.RecipeUnload(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","Recipes\\PowerMeter.rcp"), ref errorMsg);
                            _RCMModel.RecipeLoad(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","Recipes\\PowerMeter.rcp"), ref errorMsg);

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
                if (!_FlowControlRunningAbort) _FlowControlRunningAbort = true;
                _FlowControlAbort = true;
                if (MotionDashboardViewModel.AcsControllerService.IsConnected)
                {
                    MotionDashboardViewModel.AcsControllerService.HaltAllSystemAxes();
                }
                _FlowControl.Stop();
                Task.Run(async () =>
                {
                    await Task.Delay(1000);
                    await _FlowControl.StartAsync(FlowControlToken).ConfigureAwait(false);
                    _FlowControlAbort = false;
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
                if (RecipeManagerList.Count <= 0)
                {
                    StatusAlertWindowVM.ButtonType = 0;
                    StatusAlertWindowVM.AlertMessage = $"製程未選取，請選擇製程";
                    var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                    alertWindow.Owner = Application.Current.MainWindow; ;
                    alertWindow.ShowDialog();
                    return;
                }
                FlowControlHistory.Clear();

                var laserService = LaserControlVM.CurrentLaser;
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
                        foreach (var cell in RecipeManagerList)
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
                var ctx = new Recipes.RecipeRuntimeContext();
                ctx.Acs = _AcsControllerService;
                ctx.Laser = LaserControlVM.CurrentLaser;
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
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Run, "RunStop", "Run", 0, "SetLaser Run", 100));
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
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
                foreach (var cell in RecipeManagerList)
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

                AddMoveToPositionTasks(
                    RecipeManagerList[0].RecipeDxfPathInfos[0].Vertices[0].X + motion_XY_LaserOffset.Position_x,
                    RecipeManagerList[0].RecipeDxfPathInfos[0].Vertices[0].Y + motion_XY_LaserOffset.Position_y,
                    true, delayValue, delayValue);
                if (isUseLaser) _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Energy, "SetEnergyLevel", "Maximum", 0, "Measurement Energy Maximum", 100));

                bool is1stCorner = false;
                foreach (var cell in RecipeManagerList)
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
                    RecipeManagerList[0].RecipeDxfPathInfos[0].Vertices[RecipeManagerList[0].RecipeDxfPathInfos[0].Vertices.Count - 1].X + motion_XY_LaserOffset.Position_x,
                    RecipeManagerList[0].RecipeDxfPathInfos[0].Vertices[RecipeManagerList[0].RecipeDxfPathInfos[0].Vertices.Count - 1].Y + motion_XY_LaserOffset.Position_y, 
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

                var laserService = LaserControlVM.CurrentLaser;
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

                #endregion

                _Messenger?.Send(new LogMessage(LogSource.SYS, "功率量測", "FlowControl", "添加相關任務"));
                if (isUseLaser)
                {
                    AddLaserShutdownTask(laserSetting.WaveLength, delayValue, "Measurement Start Setup, Laser Off");
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Run, "RunStop", "Run", 0, "SetLaser Run", 100));
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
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

                for (double curAttenValue = pwMeasurement.StartPW; curAttenValue < pwMeasurement.EndPW; curAttenValue += pwMeasurement.IncrementalPW)
                {
                    if (isUseLaser)
                    {
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Attenuator, $"SetAttnValue{laserSetting.WaveLength}", laserSetting.WaveLength, curAttenValue, $"Measurement set AttnValue to {curAttenValue}", delayValue));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, laserSetting.WaveLength, "", 0, $"Measurement wait for emittedTime {pwMeasurement.EmittedTime}", (int)pwMeasurement.EmittedTime));
                        _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Wait, laserSetting.WaveLength, "", 0, $"Measurement wait for measurement {pwMeasurement.MeasurementTime}", (int)pwMeasurement.MeasurementTime));
                    }
                    _FlowControl.AddTask(new EnergyMaxTask(EnergyMaxControlVM.EnergyMaxAdapter, EnergyMaxTaskCommand.CallbackForUpdateValue, "CallbackForUpdateValue", delayValue));
                }
                if (isUseLaser) AddLaserShutdownTask(laserSetting.WaveLength, delayValue, "Measurement Finish, Laser Off");
                _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Stop, "FlowControl Finish", TimeSpan.FromMilliseconds(10)));
                _FlowControl.AddTask(new FlowTask(FlowControlTaskCommand.Reset, "FlowControl Finish, Reset count", TimeSpan.FromMilliseconds(10)));
            }, _ => !_IsBusy);

            LaserContinueTriggerCommand = new RelayCommand(_ =>
            {
                if (LaserControlVM.CurrentLaser != null)
                {
                    _Messenger?.Send(new LogMessage(LogSource.UI, "連續觸發", "Start", "進行連續觸發訊號"));

                    #region Set Parameters

                    _FlowControlAbort = false;
                    _FlowControlRunningAbort = false;
                    StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                    StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                    StatusAlertWindowVM.ButtonType = 1;
                    FlowControlHistory.Clear();

                    var laserService = LaserControlVM.CurrentLaser;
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
                        _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Run, "RunStop", "Run", 0, "SetLaser Run", 100));
                        _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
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

        private void DXFVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            OnPropertyChanged(e.PropertyName);
        }

        private async Task CheckStatus()
        {
            bool IsErrorCodeAlertWindowOpen = false;
            IsErrorCodeAlertWindowOpen = Application.Current.Windows.OfType<ErrorCodeAlertWindow>().Any(w => w.IsActive);
            bool needToShowErrorCodeWindow = false;
            for (int i = 0; i < DIPorts.Count; i++)
            {
                switch (i)
                {
                    case 0: //緊急停止
                        {
                            var errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == 10601);
                            if (!DIPorts[i].Value)
                            {
                                DOPorts[3].Value = true;
                                needToShowErrorCodeWindow = true;
                                if (null != errorData)
                                    ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                                else
                                    ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "DIPorts", "緊急停止"));
                                if (IsLaserConnected && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
                                {
                                    await Task.Run(async () =>
                                    {
                                        await LaserControlVM.StopAsync();
                                        Thread.Sleep(1000);
                                    });
                                }
                                if (!_FlowControlAbort && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
                                {
                                    #if DEBUG
                                    Debug.WriteLine($"緊急停止");
                                    #else
                                    _FlowControlAbort = true;
                                    #endif
                                }
                            }
                            else
                            {
                                if (null != errorData)
                                {
                                    ErrorCodeAlertWindowVM.RemoveErrorCode(errorData.Code);
                                    ErrorListDatas.Remove(errorData);
                                }
                            }
                            break;
                        }
                    case 1: //門檢
                        {
                            var errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == 15610);
                            if (!DIPorts[i].Value && !ErrorCodeAlertWindowVM.IsDoorCheckByPass)
                            {
                                DOPorts[0].Value = true;
                                needToShowErrorCodeWindow = true;
                                if (null != errorData)
                                    ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                                else
                                    ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "DIPorts", "門檢"));
                                if (IsLaserConnected && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
                                {
                                    AddLaserShutdownTask(SelectedLaserSettingItem?.Clone().WaveLength, 1000, "Exit, Laser Off");
                                    await Task.Run(async () =>
                                    {
                                        await LaserControlVM.ShutdownAsync();
                                        await LaserControlVM.StopAsync();
                                        Thread.Sleep(1000);
                                    });
                                }
                                if (!_FlowControlAbort && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
                                {
                                    _FlowControlAbort = true;
                                }
                            }
                            else
                            {
                                if (null != errorData)
                                {
                                    ErrorCodeAlertWindowVM.RemoveErrorCode(errorData.Code);
                                    ErrorListDatas.Remove(errorData);
                                }
                            }
                        }
                        break;
                }
            }

            if (null != _AcsControllerService)
            {
                var errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == 20301);
                if (_AcsControllerService.IsConnected)
                {
                    if (null != errorData)
                    {
                        ErrorCodeAlertWindowVM.RemoveErrorCode(errorData.Code);
                        ErrorListDatas.Remove(errorData);
                    }
                    if (!_IsMotorHomeAxisXBuffer)
                    {
                        errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == (15309));
                        if (null != errorData)
                            ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                        else
                            ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "AxisStatus", "AxisX尚未回Home"));
                    }
                    if (!_IsMotorHomeAxisYBuffer)
                    {
                        errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == (15319));
                        if (null != errorData)
                            ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                        else
                            ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "AxisStatus", "AxisY尚未回Home"));
                    }
                    if (_IsMotorHomeAxisXBuffer && _IsMotorHomeAxisYBuffer)
                    {
                        foreach (var axis in MotionDashboardViewModel.AxisDatas)
                        {
                            //var axisStatus = _AcsControllerService.GetAllAxisStatus(axis.AxisNo);
                            string targetAxis = "";
                            int basicCode = 0;
                            switch (axis.MotionAxis)
                            {
                                case MotionAxis.X: targetAxis = "X"; basicCode = 15303; break;
                                case MotionAxis.Y: targetAxis = "Y"; basicCode = 15313; break;
                                case MotionAxis.Z: targetAxis = "Z"; basicCode = 15323; break;
                                case MotionAxis.R: targetAxis = "R"; basicCode = 15353; break;
                                case MotionAxis.T1: targetAxis = "T1"; basicCode = 15333; break;
                                case MotionAxis.T2: targetAxis = "T2"; basicCode = 15343; break;
                                default: break;
                            }

                            MotionSettingModel msm = null;
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_R_LIMIT");
                            if (null != msm)
                            {
                                msm.Value = axis.RightLimit;
                                if (msm.Value)
                                {
                                    errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == (basicCode + 1));
                                    if (null != errorData)
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                                    else
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "AxisStatus", "RightLimit"));
                                }
                            }
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_L_LIMIT");
                            if (null != msm)
                            {
                                msm.Value = axis.LeftLimit;
                                if (msm.Value)
                                {
                                    errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == (basicCode + 0));
                                    if (null != errorData)
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                                    else
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "AxisStatus", "LeftLimit"));
                                }
                            }
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_SRLIMIT");
                            if (null != msm)
                            {
                                msm.Value = axis.SoftwareRightLimit;
                                if (msm.Value)
                                {
                                    errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == (basicCode + 3));
                                    if (null != errorData)
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                                    else
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "AxisStatus", "SoftwareRightLimit"));
                                }
                            }
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_SLLIMIT");
                            if (null != msm)
                            {
                                msm.Value = axis.SoftwareLeftLimit;
                                if (msm.Value)
                                {
                                    errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == (basicCode + 2));
                                    if (null != errorData)
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                                    else
                                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(-999, "Unknown", "AxisStatus", "SoftwareLeftLimit"));
                                }
                            }
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_ACCELE");
                            if (null != msm) msm.Value = axis.IsAccelerating;
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}_ENABLED");
                            if (null != msm) msm.Value = axis.IsEnable;
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}__INPOS");
                            if (null != msm) msm.Value = axis.IsInPosition;
                            msm = MotionStatus.FirstOrDefault(cell => cell.Name == $"{targetAxis}____MOV");
                            if (null != msm) msm.Value = axis.IsMoving;
                        }
                    }
                }
                else
                {
                    needToShowErrorCodeWindow = true;
                    if (null != errorData)
                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                    else
                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(20301, "警告停機 Warning - Stop", "執行前後 Pre/Post", "平移台控制器尚未連線 Stage controller not connected"));
                    if (!_FlowControlAbort && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
                    {
                        _FlowControlAbort = true;
                    }
                }
            }

            if (null != EnergyMaxControlVM)
            {
                var errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == 20701);
                if (!EnergyMaxControlVM.IsConnected)
                {
                    needToShowErrorCodeWindow = true;
                    if (null != errorData)
                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                    else
                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(20701, "警告停機 Warning - Stop", "執行前後 Pre/Post", "EnergyMax 尚未連線 EnergyMax not connected"));
                    if (!_FlowControlAbort && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
                    {
                        _FlowControlAbort = true;
                    }
                }
                else if (null != errorData)
                {
                    ErrorCodeAlertWindowVM.RemoveErrorCode(errorData.Code);
                    ErrorListDatas.Remove(errorData);
                }
            }

            if (null != BeamViewControlVM)
            {
                var errorData = ErrorListDatas.FirstOrDefault(cell => cell.Code == 20801);
                if (!BeamViewControlVM.IsConnected)
                {
                    needToShowErrorCodeWindow = true;
                    if (null != errorData)
                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(errorData));
                    else
                        ErrorCodeAlertWindowVM.AddErrorCode(new ErrorCodeModel(20801, "警告停機 Warning - Stop", "執行前後 Pre/Post", "BeamView 尚未連線 BeamView not connected"));
                    if (!_FlowControlAbort && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
                    {
                        _FlowControlAbort = true;
                    }
                }
                else if (null != errorData)
                {
                    ErrorCodeAlertWindowVM.RemoveErrorCode(errorData.Code);
                    ErrorListDatas.Remove(errorData);
                }
            }

            if (!IsErrorCodeAlertWindowOpen && needToShowErrorCodeWindow && !ErrorCodeAlertWindowVM.IsErrorCheckByPass)
            {
                if (_ErrorCodeAlertWindowSingleton == null || !_ErrorCodeAlertWindowSingleton.IsVisible)
                {
                    _ErrorCodeAlertWindowSingleton = new ErrorCodeAlertWindow(_Messenger, ErrorCodeAlertWindowVM);
                    _ErrorCodeAlertWindowSingleton.Owner = Application.Current.MainWindow;
                    _ErrorCodeAlertWindowSingleton.Closed += (s, e) => _ErrorCodeAlertWindowSingleton = null;
                    _ErrorCodeAlertWindowSingleton.Show();
                }
                else
                {
                    // 若已存在，BringToFront 或更新內容即可
                    _ErrorCodeAlertWindowSingleton.Activate();
                }

                if (_FlowControlAbort)
                {
                    FlowControlStopCommand.Execute(null);
                }
                Thread.Sleep(1000);
            }
        }

        private void InitializeIOControls()
        {
            AlertTowerUserControlModel = new AlertTowerControlModel(_Messenger);
            AlertTowerUserControlModel.StateCode = 0; // 初始狀態

            _IOControl = IOControlFactory.Create(IOControlVendor.Advantech, IOControlBoardType.PCIe);
            _IOManager.Register("PCIE-1756H", _IOControl);
            IOManager.Get("PCIE-1756H").IntervalTime = IntervalTime;
            bool opened = false;

            for (int i = 0; i < 1; i++)
            {
                try
                {
                    switch (i)
                    {
                        case 0:
                            IOControlInputHeader = $"PCIE-1756H,BID#0 DI";
                            IOControlOutputHeader = $"PCIE-1756H,BID#0 DO";
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "嘗試連線", "PCIE-1756H", "PCIE-1756H,BID#0"));
                            opened = IOManager.Get("PCIE-1756H").Open("PCIE-1756H,BID#0", IOControlVendor.Advantech, IOControlBoardType.PCIe);
                            if (opened)
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "嘗試連線", "PCIE-1756H", "PCIE-1756H,BID#0 OK"));
                            else
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "嘗試連線", "PCIE-1756H", "PCIE-1756H,BID#0 Fail"));
                            break;
                        case 1:
                        default:
                            IOControlInputHeader = $"DemoDevice,BID#0 DI";
                            IOControlOutputHeader = $"DemoDevice,BID#0 DO";
                            opened = IOManager.Get("PCIE-1756H").Open("DemoDevice,BID#0", IOControlVendor.Advantech, IOControlBoardType.PCIe);
                            if (opened)
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "嘗試連線", "PCIE-1756H", "DemoDevice,BID#0 OK"));
                            else
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "嘗試連線", "PCIE-1756H", "DemoDevice,BID#0 Fail"));
                            break;
                    }
                    if (opened) break;
                }
                catch (Exception ex)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "IO卡開啟失敗", "PCIE-1756H", ex.Message));
                }
            }

            //CIniFile DIOFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","IOCard.ini");
            DIPorts = new ObservableCollection<DioSettingModel>();
            DOPorts = new ObservableCollection<DioSettingModel>();
            DIOFlags = new ObservableCollection<DioSettingModel>();

            for (int i = 0; i < 32; i++)
            {
                int DIIndex = i;
                DIPorts.Add(new DioSettingModel()
                {
                    Index = i,
                    Name = string.IsNullOrEmpty(DioSettingDatas[DIIndex].Name) ? $"DI{i:000}" : DioSettingDatas[DIIndex].Name,
                    Type = DioSettingDatas[DIIndex].Type,
                    Inverse = DioSettingDatas[DIIndex].Inverse,
                    Delay = DioSettingDatas[DIIndex].Delay,
                    Reset = DioSettingDatas[DIIndex].Reset,
                    Count = DioSettingDatas[DIIndex].Count,
                    Init = DioSettingDatas[DIIndex].Init,
                    Value = false,
                    Port = i / 8,
                    Bit = i % 8
                });

                int DOIndex = 32 + i;
                var port = new DioSettingModel()
                {
                    Index = i,
                    Name = string.IsNullOrEmpty(DioSettingDatas[DOIndex].Name) ? $"DO{i:000}" : DioSettingDatas[DOIndex].Name,
                    Type = DioSettingDatas[DOIndex].Type,
                    Inverse = DioSettingDatas[DOIndex].Inverse,
                    Delay = DioSettingDatas[DOIndex].Delay,
                    Reset = DioSettingDatas[DOIndex].Reset,
                    Count = DioSettingDatas[DOIndex].Count,
                    Init = DioSettingDatas[DOIndex].Init,
                    Value = false,
                    Port = i / 8,
                    Bit = i % 8
                };
                port.SetValueCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() =>
                {
                    byte value = 0;
                    var Bits = DOPorts.Where(cell => cell.Port == port.Port).ToList();
                    foreach (var bit in Bits)
                    {
                        if (bit.Value) value |= (byte)(1 << bit.Bit);
                    }
                    IOManager.Get("PCIE-1756H").DoSetByte(port.Port, value);
                    port.Value = ((value >> port.Bit) & 0x01) != 0;
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "IO訊號變化", $"{port.Name}", $"{port.Value}"));
                    RecipeManagePageVM.VacumnStatus = DOPorts[16].Value; // CHUCK吸真空
                });
                DOPorts.Add(port);

                int DFlagIndex = 64 + i;
                DIOFlags.Add(new DioSettingModel()
                {
                    Index = i,
                    Name = string.IsNullOrEmpty(DioSettingDatas[DFlagIndex].Name) ? $"FLAG{i:00}" : DioSettingDatas[DFlagIndex].Name,
                    Type = DioSettingDatas[DFlagIndex].Type,
                    Inverse = DioSettingDatas[DFlagIndex].Inverse,
                    Delay = DioSettingDatas[DFlagIndex].Delay,
                    Reset = DioSettingDatas[DFlagIndex].Reset,
                    Count = DioSettingDatas[DFlagIndex].Count,
                    Init = DioSettingDatas[DFlagIndex].Init,
                    Value = false,
                    Port = i / 8,
                    Bit = i % 8
                });
            }

            _IOControl.StatusChanged += (s, e) =>
            {
                if (e.Port.HasValue)
                {
                    if (e.Value.HasValue)
                    {
                        int port = e.Port.Value;
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "IO訊號變化", $"{e.Direction} Port:{e.Port.Value}", $"{e.Value}"));
                        for (int i = 0; i < 8; i++)
                        {
                            if (e.Direction == IOControlDirection.Output)
                            {
                                DOPorts[port * 8 + i].Value = ((e.Value >> i) & 0x01) != 0;
                                continue;
                            }
                            else if (e.Direction == IOControlDirection.Input)
                            {
                                DIPorts[port * 8 + i].Value = ((e.Value >> i) & 0x01) != 0;
                            }
                        }
                        if (!DIPorts[0].Value) //緊急停止
                        {
                            DOPorts[3].Value = true;
                        }
                    }
                }
            };
        }

        private void InitializeMotionControls()
        {
            //CIniFile MotionStatusFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","MotionData.ini");

            var MotionSettingStatusDatas = MotionSettingDatas.Where(_ => _.Type == "STATUS").ToList();
            MotionStatus = new ObservableCollection<MotionSettingModel>();
            for (int i = 0; i < MotionSettingStatusDatas.Count; i++)
            {
                //var content = MotionStatusFile.GetKeyValue($"MotionStatus{i}", "Content", $"MotionStatus{i}");
                MotionStatus.Add(new MotionSettingModel() 
                { 
                    Name = MotionSettingStatusDatas[i].Name,
                    Type = MotionSettingStatusDatas[i].Type,
                    Axis_idx = MotionSettingStatusDatas[i].Axis_idx,
                    Inverse = MotionSettingStatusDatas[i].Inverse,
                    Count = MotionSettingStatusDatas[i].Count,
                    Value = false
                });
            }

            MotionPositionData = new ObservableCollection<MotionPositionsModel>();
            for (int i = 0; i < MotionPositionsDatas.Count; i++)
            {
                MotionPositionData.Add(new MotionPositionsModel()
                {
                    Name = MotionPositionsDatas[i].Name,
                    Position_x = MotionPositionsDatas[i].Position_x,
                    Position_y = MotionPositionsDatas[i].Position_y,
                    Position_z = MotionPositionsDatas[i].Position_z,
                    Position_r = MotionPositionsDatas[i].Position_r,
                    Position_t1 = MotionPositionsDatas[i].Position_t1,
                    Type = MotionPositionsDatas[i].Type
                });
            }

            //_AcsControllerService = new AcsControllerService(_Messenger);
            MotionDashboardViewModel = new MotionDashboardControlModel(_Messenger);
            _AcsControllerService = MotionDashboardViewModel.AcsControllerService;
            //_AcsControllerService.PegFired += PegHandler;
            AxisData axisT1Data = MotionDashboardViewModel.AxisDatas.FirstOrDefault(x => x.AxisNo == AxisT1);
            MotionPositionsModel T1_Pos_P0 = MotionPositionsDatas.FirstOrDefault(x => x.Name == "T1_Pos_P0");
            MotionPositionsModel T1_Pos_P1 = MotionPositionsDatas.FirstOrDefault(x => x.Name == "T1_Pos_P1");
            if (null != T1_Pos_P0 && null != T1_Pos_P1)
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
                                    var cell = new MotionPositionsModel()
                                    {
                                        Name = $"Point{MotionPositionData.Count + 1}",
                                        Position_x = MotionDashboardViewModel.StagePosXValue,
                                        Position_y = MotionDashboardViewModel.StagePosYValue,
                                        Position_z = MotionDashboardViewModel.StagePosZValue,
                                        Position_r = MotionDashboardViewModel.StagePosRValue,
                                        Position_t1 = MotionDashboardViewModel.StagePosT1Value,
                                        Type = 0
                                    };
                                    MotionPositionsDatas.Add(cell);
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
                                                _Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", $"Set {SelectedMotionPosition.Name}", $"({SelectedMotionPosition.Position_x}, {SelectedMotionPosition.Position_y}) > ({MotionDashboardViewModel.StagePosXValue- refPosition.Position_x}, {MotionDashboardViewModel.StagePosYValue - refPosition.Position_y})"));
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
                                    // 1. 取得DB現有Name清單
                                    List<string> dbNames = new List<string>();
                                    using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
                                    {
                                        connection.Open();
                                        string sql = "SELECT Name FROM Motion_Positions";
                                        using (var command = new SQLiteCommand(sql, connection))
                                        using (var reader = command.ExecuteReader())
                                        {
                                            while (reader.Read())
                                            {
                                                dbNames.Add(reader.GetString(0));
                                            }
                                        }
                                    }

                                    // 2. 取得Memory現有Name清單
                                    var memoryNames = MotionPositionsDatas.Select(x => x.Name).ToList();

                                    // 3. Insert or Update
                                    foreach (var model in MotionPositionsDatas)
                                    {
                                        if (dbNames.Contains(model.Name))
                                        {
                                            UpdateMotionPosition(model); // 已存在則更新
                                        }
                                        else
                                        {
                                            InsertMotionPosition(model); // 不存在則新增
                                        }
                                    }

                                    // 4. Delete
                                    foreach (var dbName in dbNames)
                                    {
                                        if (!memoryNames.Contains(dbName))
                                        {
                                            DeleteMotionPosition(dbName); // DB有但Memory沒有，則刪除
                                        }
                                    }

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
                                    if (ReloadMotionPosition())
                                    {
                                    }
                                    break;
                                }
                            case EngStageSubPageEnum.Delete:
                                {
                                    //_Messenger?.Send(new LogMessage(LogSource.SYS, "EngStagePointCommand", "Delete", $"欲刪除:{SelectedMotionPosition.Name}"));
                                    MotionPositionsDatas.Remove(SelectedMotionPosition);
                                    SelectedMotionPosition = null;
                                    break;
                                }
                        }
                    }
                }
            });
            //SelectedMotionPosition.PosX, SelectedMotionPosition.PosY, SelectedMotionPosition.PosZ);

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
                        case "Laser": default:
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
                        case "Laser": default:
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
                        outputFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs",$"Mapping2D_Check{DateTime.Now:yyyyMMdd}.csv");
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
                            var deltaX = MotionDashboardViewModel.StagePosXValue- x;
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
            CIniFile VisionFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","Vision.ini"));

            string mode = VisionFile.GetKeyValue("CAMERA01", "Type", "OPT");
            VisionControlVM = new VisionUserControlModel(_Messenger, mode);
            VisionControlVM.UseSupportLine = UseSupprtLine;
            VisionControlVM.PropertyChanged += VisionControlVM_PropertyChanged;
            VisionControlVM.Connect();
            OnPropertyChanged(nameof(IsVisionControlConnected));

            int type = int.Parse(VisionFile.GetKeyValue("EagleView", "Type", "0"));
            UseEagleView = VisionFile.GetKeyValue("EagleView", "Type", "0") == "1";
            if (UseEagleView)
            {
                RealSenseControlVM = new RealSenseControlModel(_Messenger);
                RealSenseControlVM.PropertyChanged += RealSenseControlVM_PropertyChanged;
                RealSenseControlVM.Connect();
                OnPropertyChanged(nameof(IsRealsenseConnected));
            }
            
            LighControlIPAddress = VisionFile.GetKeyValue("LightControl", "IPAddress", "192.168.1.20");
            LighControlChannelCount = int.Parse(VisionFile.GetKeyValue("LightControl", "ChannelCount", "4"));
            LighControlValue_0 = int.Parse(VisionFile.GetKeyValue("LightControl", "Channel0", "0"));
            LighControlValue_1 = int.Parse(VisionFile.GetKeyValue("LightControl", "Channel1", "0"));
            LighControlValue_2 = int.Parse(VisionFile.GetKeyValue("LightControl", "Channel2", "0"));
            LighControlValue_3 = int.Parse(VisionFile.GetKeyValue("LightControl", "Channel3", "0"));
            OPTLightControlModel = new OPTLightControlModel();
            OPTLightControlModel.Connect(LighControlIPAddress);
            OnPropertyChanged(nameof(IsLightControlConnected));
            if (OPTLightControlModel.IsConnected)
            {
                for (int i = 0; i < LighControlChannelCount && i < _LighControlValueDefault.Length; i++)
                {
                    _LighControlValueDefault[i] = int.Parse(VisionFile.GetKeyValue("LightControl", $"Channel{i}", "0"));
                    if (OPTLightControlModel.TurnLight(i + 1, true))
                    {
                        OPTLightControlModel.SetLight(i + 1, _LighControlValue[i]);
                    }
                }
            }
        }

        private void InitializeSerialControls()
        {
            CIniFile PressureMeterFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","PressureMeter.ini"));

            IsNeedReconnect = PressureMeterFile.GetKeyValue("PressureMeter", "reconnect", "1") == "1";

            string[] sp = PressureMeterFile.GetKeyValue("PressureMeter", "dev_parameter", "").Replace("\"", "").Split(';');
            //"COM10;9600;0;0;1,2,3,4,5,6,7,8,10;1,1,1,1,1,1,1,1,2"
            if (sp.Length == 7)
            {
                var config = new SerialConfig
                {
                    PortName = sp[0],
                    BaudRate = int.Parse(sp[1]),
                    Parity = System.IO.Ports.Parity.None,
                    DataBits = 8,
                    StopBits = System.IO.Ports.StopBits.One,
                    PackageType = Win_SerialControl_DLL.Enum.EnumPackageType.ModbusRTU,
                    NewLine = "\n"
                };
                SerialConfig = config;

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

                SerialControlService.IsDebug = false;
                SerialControlService.DataReceivedByte += serialDataReceivedHandler;
                IsSerialControlOpend = SerialControlService.Open(SerialConfig);

                if (_serialPollingTimer != null)
                {
                    _serialPollingTimer.Stop();
                    _serialPollingTimer = null;
                }

                _serialPollingTimer = new DispatcherTimer();
                _serialPollingTimer.Interval = TimeSpan.FromMilliseconds(66);
                _serialPollingTimer.Tick += async (s, e) =>
                {
                    if (_IsSerialPolling) return;
                    _IsSerialPolling = true;

                    try
                    {
                        await Task.Run(() =>
                        {
                            IsSerialControlOpend = SerialControlService.IsOpen;
                            if (IsSerialControlOpend)
                            {
                                foreach (var cell in _SerialControlIDs)
                                {
                                    if (IsSerialControlOpend)
                                    {
                                        if (cell > 8)
                                        {
                                            SerialControlService.ModbusReadHoldingRegisters((byte)cell, 0, 4, 2);
                                        }
                                        else
                                        {
                                            SerialControlService.ModbusReadHoldingRegisters((byte)cell, 0, 4);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                if (SerialControlService.IsOpen)
                                    SerialControlService.Close();
                                if (IsNeedReconnect)
                                {
                                    Thread.Sleep(100);
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Serial已斷線", $"Port{SerialConfig.PortName} 嘗試重連", $"Port{SerialConfig.PortName} 嘗試重連"));
                                    IsSerialControlOpend = SerialControlService.Open(SerialConfig);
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
            var laserControlModel = new SerialControlPaserModels() { };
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
            CIniFile DXFFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","DXF.ini"));

            DxfTempFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","dxfTemps");
            if (!Directory.Exists(DxfTempFilePath)) Directory.CreateDirectory(DxfTempFilePath);
            DXFVM = new DxfCanvasUserControlModel();
            DXFVM.ControlWidth = DXFFile.GetKeyValue("DXF_ViewModel", "ControlWidth", 320);
            DXFVM.ControlHeight = DXFFile.GetKeyValue("DXF_ViewModel", "ControlHeight", 180);
            DXFVM.AllowSelectedListSize = DXFFile.GetKeyValue("DXF_ViewModel", "AllowSelectedListSize", 1);
            DXFVM.DrawThick = DXFFile.GetKeyValue("DXF_ViewModel", "DrawThick", 0.5);
            DXFVM.IsUseSupportLine = DXFFile.GetKeyValue("DXF_ViewModel", "IsUseSupportLine", 0) == 1;
            DXFVM.IsUseSpotLight = true;// false;
            DXFVM.CurrentMouseMode = MouseModeEnum.Zoom;
            DXFVM.AllowSelectedListSize = 1;
            DXFVM.PropertyChanged += DXFVM_PropertyChanged;
            DXF_Count_Max = DXFFile.GetKeyValue("DXF_Settings", "DXF_Count_Max", 1);
        }

        private void InitializeLaserControls()
        {
            //CIniFile LaserControlFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "superbcon.dev"));
            CIniFile LaserControlFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "LaserControl.ini"));
            string module = LaserControlFile.GetKeyValue("LaserControl", "Module", "Default");
            string deviceModel = LaserControlFile.GetKeyValue("LaserControl", "DeviceModel", "Default");
            LaserControlVM = new LaserControlModel();
            LaserControlVM.Connect();

            //CIniFile BeamViewFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "superbcon.dev"));
            CIniFile BeamViewFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "BeamView.ini"));
            int type = int.Parse(BeamViewFile.GetKeyValue("BeamView", "Type", "0"));
            UseBeamView = BeamViewFile.GetKeyValue("BeamView", "Type", "0") == "1";
            BeamViewControlVM = new BeamViewUserControlModel(_Messenger);
            BeamViewControlVM.RefreshProfileCommand.Execute(null);
            OnPropertyChanged(nameof(BeamViewImageSource));
            OnPropertyChanged(nameof(BeamViewFileName));
            OnPropertyChanged(nameof(BeamViewFileDateTime));

            CIniFile EnergyMaxFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "EnergyMax.ini"));
            EnergyMaxControlVM = new EnergyMaxUserControlModel(_Messenger);
            Task.Run(async () =>
            {
                await EnergyMaxControlVM.Connect();
            });

            SaveParameterCommand = new RelayCommand(param =>
            {
                string flag = param as string;
                List<string> dbNames = new List<string>();
                List<string> memoryNames = new List<string>();
                switch (flag)
                {
                    case "Laser.Setting":
                        // 1. 取得DB現有Name清單
                        using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
                        {
                            connection.Open();
                            string sql = "SELECT Name FROM Laser_Setting";
                            using (var command = new SQLiteCommand(sql, connection))
                            using (var reader = command.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    dbNames.Add(reader.GetString(0));
                                }
                            }
                        }

                        // 2. 取得Memory現有Name清單
                        memoryNames = LaserSettingDatas.Select(x => x.Name).ToList();

                        // 3. Insert or Update
                        foreach (var model in LaserSettingDatas)
                        {
                            if (dbNames.Contains(model.Name))
                            {
                                UpdateLaserSetting(model); // 已存在則更新
                            }
                            else
                            {
                                InsertLaserSetting(model); // 不存在則新增
                            }
                        }

                        // 4. Delete
                        foreach (var dbName in dbNames)
                        {
                            if (!memoryNames.Contains(dbName))
                            {
                                DeleteDBSetting("Laser_Setting", dbName); // DB有但Memory沒有，則刪除
                            }
                        }

                        _Messenger?.Send(new LogMessage(LogSource.SYS, "SaveParameterCommand", "Save", "LaserSettingDatas已同步到資料庫"));
                        break;
                    case "Laser.Measurement":
                        {
                            // 1. 取得DB現有Name清單
                            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
                            {
                                connection.Open();
                                string sql = "SELECT Name FROM PWMeasurement";
                                using (var command = new SQLiteCommand(sql, connection))
                                using (var reader = command.ExecuteReader())
                                {
                                    while (reader.Read())
                                    {
                                        dbNames.Add(reader.GetString(0));
                                    }
                                }
                            }

                            // 2. 取得Memory現有Name清單
                            memoryNames = PWMeasurementDatas.Select(x => x.Name).ToList();

                            // 3. Insert or Update
                            foreach (var model in PWMeasurementDatas)
                            {
                                if (dbNames.Contains(model.Name))
                                {
                                    UpdatePWMeasurement(model); // 已存在則更新
                                }
                                else
                                {
                                    InsertPWMeasurement(model); // 不存在則新增
                                }
                            }

                            // 4. Delete
                            foreach (var dbName in dbNames)
                            {
                                if (!memoryNames.Contains(dbName))
                                {
                                    DeleteDBSetting("PWMeasurement", dbName); // DB有但Memory沒有，則刪除
                                }
                            }

                            _Messenger?.Send(new LogMessage(LogSource.SYS, "SaveParameterCommand", "Save", "PWMeasurementDatas已同步到資料庫"));
                            break;
                        }
                    case "Laser.MeasurementData":
                        {
                            break;
                        }
                }
            });

            SaveParameterAsCommand = new RelayCommand(param =>
            {
                string flag = param as string;
                switch (flag)
                {
                    case "Laser.Setting":
                        var newItem = new LaserSettingModel
                        {
                            Name = SelectedLaserSettingItem.Name + "_Copy",
                            WaveLength = SelectedLaserSettingItem.WaveLength,
                            AttnValue = SelectedLaserSettingItem.AttnValue,
                            LaserEnergy = SelectedLaserSettingItem.LaserEnergy
                        };
                        LaserSettingDatas.Add(newItem);
                        SelectedLaserSettingItem = newItem;
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "SaveParameterAsCommand", "Save As", $"已複製設定檔: {newItem.Name}"));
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
                                if (System.IO.Directory.Exists(supportDir))
                                {
                                    var files = System.IO.Directory.GetFiles(supportDir, "*.pfc");
                                    foreach (var file in files)
                                    {
                                        string fileName = System.IO.Path.GetFileName(file);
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
                if (_IsLaserControlPolling) return; // 防止重疊執行
                _IsLaserControlPolling = true;

                try
                {
                    if (LaserControlVM == null || !LaserControlVM.IsConnected) return;

                    var laser = LaserControlVM.CurrentLaser;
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

        private void RunInitializeRecipe()
        {
            try
            {
                var ctx = new Recipes.RecipeRuntimeContext
                {
                    Acs = _AcsControllerService,
                    Laser = LaserControlVM?.CurrentLaser,
                    IOControl = _IOControl,
                    AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0,
                    AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1,
                    IsAbortRequested = () => _FlowControlAbort
                };

                var factory = new Recipes.RecipeFactory();
                var xamlPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Files", "Recipes", "Initialize.xaml");

                if (!System.IO.File.Exists(xamlPath))
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS,
                        "Initialize Recipe", "File Not Found", xamlPath));
                    return;
                }

                var recipe = factory.LoadFromXaml(xamlPath);
                var errors = factory.Validate(recipe, ctx);
                if (errors != null && errors.Count > 0)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS,
                        "Initialize Recipe", "Validate Error",
                        string.Join("\r\n", errors)));
                    return;
                }

                foreach (var task in factory.Compile(recipe, ctx))
                    _FlowControl.AddTask(task);

                _Messenger?.Send(new LogMessage(LogSource.SYS,
                    "Initialize Recipe", "Enqueued", "Initialize.xaml OK"));
            }
            catch (Exception ex)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS,
                    "Initialize Recipe", "Error", ex.Message));
            }
        }

        #region FlowControl

        private bool CheckDeviceConnections(bool bMotion, bool bLaser, bool bBeamView, bool bEnergyMax, out string errorMsg)
        {
            var errors = new List<string>();
            if (bMotion && !MotionDashboardViewModel.IsConnected) errors.Add("ACS未連線");
            if (bLaser && !LaserControlVM.IsConnected) errors.Add("Laser未連線");
            if (bBeamView && !BeamViewControlVM.IsConnected) errors.Add("BeamView未連線");
            if (bEnergyMax && !EnergyMaxControlVM.IsConnected) errors.Add("EnergyMax未連線");
            errorMsg = string.Join("、", errors);
            return errors.Count == 0;
        }

        private void AddLaserShutdownTask(string waveLength = "532nm", int delayValue = 1000, string description = "Laser OFF")
        {
            var laserService = LaserControlVM.CurrentLaser;
            _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Energy, "SetEnergyLevel", "OFF", 0, $"{description}", delayValue));
            _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.PGConfig, "SetPGConfig", waveLength, 0, $"{description} change wavelength : {waveLength}", delayValue));
            _FlowControl.AddTask(new LaserTask(laserService, LaserTaskCommand.Attenuator, $"SetAttnValue{waveLength}", waveLength, 0, $"{description} set AttnValue to 0", delayValue));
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

        #endregion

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

        private void InitializeSQLite()
        {
            if (!File.Exists(_PathDat))
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "資料庫檔案不存在", _PathDat, "請確認資料庫檔案是否存在"));
                return;
            }
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commantText = "";

                //AccountDatas
                var rtnAccountModel = new List<AccountModel>();
                commantText = "SELECT * FROM Account";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxNo = reader.GetOrdinal("No");
                    int idxAccount = reader.GetOrdinal("Account");
                    int idxPassword = reader.GetOrdinal("Password");
                    int idxUserLevel = reader.GetOrdinal("UserLevel");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new AccountModel
                            {
                                No = !reader.IsDBNull(idxNo) ? reader.GetString(idxNo) : "",
                                Account = !reader.IsDBNull(idxAccount) ? reader.GetString(idxAccount) : "",
                                Password = !reader.IsDBNull(idxPassword) ? reader.GetString(idxPassword) : "",
                                UserLevel = !reader.IsDBNull(idxUserLevel) ? reader.GetString(idxUserLevel) : ""
                            };
                            rtnAccountModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Account資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                AccountDatas = new ObservableCollection<AccountModel>(rtnAccountModel);

                //AuthorityByUserLevelDatas
                var rtnAuthorityByUserLevelModel = new List<AuthorityByUserLevelModel>();
                commantText = "SELECT * FROM AuthorityByUserLevel";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxItem = reader.GetOrdinal("Item");
                    int idxAdmin = reader.GetOrdinal("Admin");
                    int idxEngineer = reader.GetOrdinal("Engineer");
                    int idxOperator = reader.GetOrdinal("Operator");
                    int idxVisible = reader.GetOrdinal("Visible");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new AuthorityByUserLevelModel
                            {
                                Item = !reader.IsDBNull(idxItem) ? reader.GetString(idxItem) : "",
                                Admin = !reader.IsDBNull(idxAdmin) ? Convert.ToBoolean(reader.GetValue(idxAdmin)) : false,
                                Engineer = !reader.IsDBNull(idxEngineer) ? Convert.ToBoolean(reader.GetValue(idxEngineer)) : false,
                                Operator = !reader.IsDBNull(idxOperator) ? Convert.ToBoolean(reader.GetValue(idxOperator)) : false,
                                Visible = !reader.IsDBNull(idxVisible) ? Convert.ToBoolean(reader.GetValue(idxVisible)) : true
                            };
                            rtnAuthorityByUserLevelModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取AuthorityByUserLevel資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                AuthorityByUserLevelDatas = new ObservableCollection<AuthorityByUserLevelModel>(rtnAuthorityByUserLevelModel);

                UserMode = 2; //預設Operator登入

                // LCIGalvoControlDatas
                var rtnLCIGalvoControlModel = new List<LCIGalvoControlModel>();
                commantText = "SELECT * FROM LCI_Galvo_Control";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxLci_WCtrl = reader.GetOrdinal("Lci_WCtrl");
                    int idxLci_WMode = reader.GetOrdinal("Lci_WMode");
                    int idxLci_Repeat = reader.GetOrdinal("Lci_Repeat");
                    int idxLci_RepeatMode = reader.GetOrdinal("Lci_RepeatMode");
                    int idxLci_Mode = reader.GetOrdinal("Lci_Mode");
                    int idxLci_PulseW = reader.GetOrdinal("Lci_PulseW");
                    int idxLci_Interval = reader.GetOrdinal("Lci_Interval");
                    int idxLci_Speed = reader.GetOrdinal("Lci_Speed");
                    int idxLci_Acc = reader.GetOrdinal("Lci_Acc");
                    int idxLci_Dec = reader.GetOrdinal("Lci_Dec");
                    int idxMark_speed = reader.GetOrdinal("Mark_speed");
                    int idxJump_speed = reader.GetOrdinal("Jump_speed");
                    int idxStart_delay = reader.GetOrdinal("Start_delay");
                    int idxEnd_delay = reader.GetOrdinal("End_delay");
                    int idxHead_extension = reader.GetOrdinal("Head_extension");
                    int idxTail_extension = reader.GetOrdinal("Tail_extension");
                    int idxDefocus = reader.GetOrdinal("Defocus");
                    int idxDirection = reader.GetOrdinal("Direction");
                    int idxWidth_num = reader.GetOrdinal("Width_num");
                    int idxWidth_offset = reader.GetOrdinal("Width_offset");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new LCIGalvoControlModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Lci_WCtrl = !reader.IsDBNull(idxLci_WCtrl) ? reader.GetInt32(idxLci_WCtrl) : 0,
                                Lci_WMode = !reader.IsDBNull(idxLci_WMode) ? reader.GetString(idxLci_WMode) : "",
                                Lci_Repeat = !reader.IsDBNull(idxLci_Repeat) ? reader.GetInt32(idxLci_Repeat) : 0,
                                Lci_RepeatMode = !reader.IsDBNull(idxLci_RepeatMode) ? reader.GetString(idxLci_RepeatMode) : "",
                                Lci_Mode = !reader.IsDBNull(idxLci_Mode) ? reader.GetString(idxLci_Mode) : "",
                                Lci_PulseW = !reader.IsDBNull(idxLci_PulseW) ? reader.GetDouble(idxLci_PulseW) : 0,
                                Lci_Interval = !reader.IsDBNull(idxLci_Interval) ? reader.GetDouble(idxLci_Interval) : 0,
                                Lci_Speed = !reader.IsDBNull(idxLci_Speed) ? reader.GetDouble(idxLci_Speed) : 0,
                                Lci_Acc = !reader.IsDBNull(idxLci_Acc) ? reader.GetDouble(idxLci_Acc) : 0,
                                Lci_Dec = !reader.IsDBNull(idxLci_Dec) ? reader.GetDouble(idxLci_Dec) : 0,
                                Mark_speed = !reader.IsDBNull(idxMark_speed) ? reader.GetDouble(idxMark_speed) : 0,
                                Jump_speed = !reader.IsDBNull(idxJump_speed) ? reader.GetDouble(idxJump_speed) : 0,
                                Start_delay = !reader.IsDBNull(idxStart_delay) ? reader.GetDouble(idxStart_delay) : 0,
                                End_delay = !reader.IsDBNull(idxEnd_delay) ? reader.GetDouble(idxEnd_delay) : 0,
                                Head_extension = !reader.IsDBNull(idxHead_extension) ? reader.GetDouble(idxHead_extension) : 0,
                                Tail_extension = !reader.IsDBNull(idxTail_extension) ? reader.GetDouble(idxTail_extension) : 0,
                                Defocus = !reader.IsDBNull(idxDefocus) ? reader.GetDouble(idxDefocus) : 0,
                                Direction = !reader.IsDBNull(idxDirection) ? reader.GetInt32(idxDirection) : 0,
                                Width_num = !reader.IsDBNull(idxWidth_num) ? reader.GetDouble(idxWidth_num) : 0,
                                Width_offset = !reader.IsDBNull(idxWidth_offset) ? reader.GetDouble(idxWidth_offset) : 0
                            };
                            rtnLCIGalvoControlModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取LCI_Galvo_Control資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                LCIGalvoControlDatas = new ObservableCollection<LCIGalvoControlModel>(rtnLCIGalvoControlModel);

                // LaserSettingDatas
                var rtnLaserSettingModel = new List<LaserSettingModel>();
                commantText = "SELECT * FROM Laser_Setting";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxLaserPower = reader.GetOrdinal("LaserPower");
                    int idxLaserEnergy = reader.GetOrdinal("LaserEnergy");
                    int idxLaserRepetitionRate = reader.GetOrdinal("LaserRepetitionRate");
                    int idxLaserPulseDuration = reader.GetOrdinal("LaserPulseDuration");
                    int idxLaserTriggerType = reader.GetOrdinal("LaserTriggerType");
                    int idxLaserBurstType = reader.GetOrdinal("LaserBurstType");
                    int idxLaserBurstCount = reader.GetOrdinal("LaserBurstCount");
                    int idxPfcFile = reader.GetOrdinal("PfcFile");
                    int idxAttnValue = reader.GetOrdinal("AttnValue");
                    int idxWaveLength = reader.GetOrdinal("WaveLength");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new LaserSettingModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                LaserPower = !reader.IsDBNull(idxLaserPower) ? reader.GetDouble(idxLaserPower) : 0,
                                LaserEnergy = !reader.IsDBNull(idxLaserEnergy) ? reader.GetDouble(idxLaserEnergy) : 0,
                                LaserRepetitionRate = !reader.IsDBNull(idxLaserRepetitionRate) ? reader.GetDouble(idxLaserRepetitionRate) : 0,
                                LaserPulseDuration = !reader.IsDBNull(idxLaserPulseDuration) ? reader.GetDouble(idxLaserPulseDuration) : 0,
                                LaserTriggerType = !reader.IsDBNull(idxLaserTriggerType) ? reader.GetInt32(idxLaserTriggerType) : 0,
                                LaserBurstType = !reader.IsDBNull(idxLaserBurstType) ? reader.GetString(idxLaserBurstType) : "",
                                LaserBurstCount = !reader.IsDBNull(idxLaserBurstCount) ? reader.GetInt32(idxLaserBurstCount) : 0,
                                PfcFile = !reader.IsDBNull(idxPfcFile) ? reader.GetString(idxPfcFile) : "",
                                AttnValue = !reader.IsDBNull(idxAttnValue) ? reader.GetDouble(idxAttnValue) : 0,
                                WaveLength = !reader.IsDBNull(idxName) ? reader.GetString(idxWaveLength) : ""
                            };
                            rtnLaserSettingModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Laser_Setting資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                LaserSettingDatas = new ObservableCollection<LaserSettingModel>(rtnLaserSettingModel);
                SelectedLaserSettingItem = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532")) ?? (LaserSettingDatas.Count > 0 ? LaserSettingDatas[0] : null);

                // PWMeasurementDatas
                var rtnPWMeasurementModel = new List<PWMeasurementModel>();
                commantText = "SELECT * FROM PWMeasurement";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxStartPW = reader.GetOrdinal("StartPW");
                    int idxEndPW = reader.GetOrdinal("EndPW");
                    int idxIncrementalPW = reader.GetOrdinal("IncrementalPW");
                    int idxEmittedTime = reader.GetOrdinal("EmittedTime");
                    int idxMeasurementTime = reader.GetOrdinal("MeasurementTime");
                    int idxPWLimits = reader.GetOrdinal("PWLimits");
                    int idxCoolingTime = reader.GetOrdinal("CoolingTime");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new PWMeasurementModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                StartPW = !reader.IsDBNull(idxStartPW) ? reader.GetDouble(idxStartPW) : 0,
                                EndPW = !reader.IsDBNull(idxEndPW) ? reader.GetDouble(idxEndPW) : 0,
                                IncrementalPW = !reader.IsDBNull(idxIncrementalPW) ? reader.GetDouble(idxIncrementalPW) : 0,
                                EmittedTime = !reader.IsDBNull(idxEmittedTime) ? reader.GetDouble(idxEmittedTime) : 0,
                                MeasurementTime = !reader.IsDBNull(idxMeasurementTime) ? reader.GetDouble(idxMeasurementTime) : 0,
                                PWLimits = !reader.IsDBNull(idxPWLimits) ? reader.GetDouble(idxPWLimits) : 0,
                                CoolingTime = !reader.IsDBNull(idxCoolingTime) ? reader.GetDouble(idxCoolingTime) : 0
                            };
                            rtnPWMeasurementModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取PWMeasurement資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                PWMeasurementDatas = new ObservableCollection<PWMeasurementModel>(rtnPWMeasurementModel);
                SelectedPWMeasurement = PWMeasurementDatas.FirstOrDefault(x => x.Name.Contains("532")) ?? (PWMeasurementDatas.Count > 0 ? PWMeasurementDatas[0] : null);

                // DioSettingDatas
                var rtnDioSettingModel = new List<DioSettingModel>();
                commantText = "SELECT * FROM Dio_Setting";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxType = reader.GetOrdinal("Type");
                    int idxInverse = reader.GetOrdinal("Inverse");
                    int idxDelay = reader.GetOrdinal("Delay");
                    int idxReset = reader.GetOrdinal("Reset");
                    int idxCount = reader.GetOrdinal("Count");
                    int idxInit = reader.GetOrdinal("Init");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new DioSettingModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Type = !reader.IsDBNull(idxType) ? reader.GetString(idxType) : "",
                                Inverse = !reader.IsDBNull(idxInverse) ? reader.GetInt32(idxInverse) : 0,
                                Delay = !reader.IsDBNull(idxDelay) ? reader.GetDouble(idxDelay) : 0,
                                Reset = !reader.IsDBNull(idxReset) ? reader.GetInt32(idxReset) : 0,
                                Count = !reader.IsDBNull(idxCount) ? reader.GetDouble(idxCount) : 0,
                                Init = !reader.IsDBNull(idxInit) ? reader.GetInt32(idxInit) : 0
                            };
                            rtnDioSettingModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Dio_Setting資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                DioSettingDatas = new ObservableCollection<DioSettingModel>(rtnDioSettingModel);

                // ErrorListDatas
                var rtnErrorListModel = new List<ErrorListModel>();
                commantText = "SELECT * FROM Error_List";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxCode = reader.GetOrdinal("Code");
                    int idxLevel = reader.GetOrdinal("Level");
                    int idxAction = reader.GetOrdinal("Action");
                    int idxType = reader.GetOrdinal("Type");
                    int idxDescriptions = reader.GetOrdinal("Descriptions");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new ErrorListModel
                            {
                                Code = !reader.IsDBNull(idxCode) ? reader.GetInt32(idxCode) : 0,
                                Level = !reader.IsDBNull(idxLevel) ? reader.GetString(idxLevel) : "",
                                Action = !reader.IsDBNull(idxAction) ? reader.GetString(idxAction) : "",
                                Type = !reader.IsDBNull(idxType) ? reader.GetString(idxType) : "",
                                Descriptions = !reader.IsDBNull(idxDescriptions) ? reader.GetString(idxDescriptions) : ""
                            };
                            rtnErrorListModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Error_List資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                ErrorListDatas = new ObservableCollection<ErrorListModel>(rtnErrorListModel);

                // GaugeLimitDatas
                var rtnGaugeLimitModel = new List<GaugeLimitModel>();
                commantText = "SELECT * FROM Gauge_Limits";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxHigh = reader.GetOrdinal("High");
                    int idxLow = reader.GetOrdinal("Low");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new GaugeLimitModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                High = !reader.IsDBNull(idxHigh) ? reader.GetDouble(idxHigh) : 0,
                                Low = !reader.IsDBNull(idxLow) ? reader.GetDouble(idxLow) : 0
                            };
                            rtnGaugeLimitModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Gauge_Limits資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                GaugeLimitDatas = new ObservableCollection<GaugeLimitModel>(rtnGaugeLimitModel);

                // MotionPositionsDatas
                var rtnMotionPositionsModel = new List<MotionPositionsModel>();
                commantText = "SELECT * FROM Motion_Positions";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxPosition_x = reader.GetOrdinal("Position_x");
                    int idxPosition_y = reader.GetOrdinal("Position_y");
                    int idxPosition_z = reader.GetOrdinal("Position_z");
                    int idxPosition_r = reader.GetOrdinal("Position_r");
                    int idxPosition_t1 = reader.GetOrdinal("Position_t1");
                    int idxType = reader.GetOrdinal("Type");
                    int idxDeletable = reader.GetOrdinal("deletable");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new MotionPositionsModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Position_x = !reader.IsDBNull(idxPosition_x) ? reader.GetDouble(idxPosition_x) : 0,
                                Position_y = !reader.IsDBNull(idxPosition_y) ? reader.GetDouble(idxPosition_y) : 0,
                                Position_z = !reader.IsDBNull(idxPosition_z) ? reader.GetDouble(idxPosition_z) : 0,
                                Position_r = !reader.IsDBNull(idxPosition_r) ? reader.GetDouble(idxPosition_r) : 0,
                                Position_t1 = !reader.IsDBNull(idxPosition_t1) ? reader.GetDouble(idxPosition_t1) : 0,
                                Type = !reader.IsDBNull(idxType) ? reader.GetInt32(idxType) : 0,
                                Deletable = !reader.IsDBNull(idxDeletable) ? Convert.ToBoolean(reader.GetValue(idxDeletable)) : true
                            };
                            rtnMotionPositionsModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Motion_Positions資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                MotionPositionsDatas = new ObservableCollection<MotionPositionsModel>(rtnMotionPositionsModel);

                // MotionSettingDatas
                var rtnMotionSettingModel = new List<MotionSettingModel>();
                commantText = "SELECT * FROM Motion_Setting";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxType = reader.GetOrdinal("Type");
                    int idxAxis_idx = reader.GetOrdinal("Axis_idx");
                    int idxInverse = reader.GetOrdinal("Inverse");
                    int idxCount = reader.GetOrdinal("Count");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new MotionSettingModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Type = !reader.IsDBNull(idxType) ? reader.GetString(idxType) : "",
                                Axis_idx = !reader.IsDBNull(idxAxis_idx) ? reader.GetString(idxAxis_idx) : "",
                                Inverse = !reader.IsDBNull(idxInverse) ? reader.GetInt32(idxInverse) : 0,
                                Count = !reader.IsDBNull(idxCount) ? reader.GetDouble(idxCount) : 0
                            };
                            rtnMotionSettingModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Motion_Setting資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                MotionSettingDatas = new ObservableCollection<MotionSettingModel>(rtnMotionSettingModel);

                // RecipeListDatas
                var rtnRecipeListModel = new List<RecipeListModel>();
                commantText = "SELECT * FROM Recipe_List";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxDxfNum = reader.GetOrdinal("Dxf_num");
                    int idxObjNum = reader.GetOrdinal("Obj_num");
                    int idxPathType = reader.GetOrdinal("Path_type");
                    int idxDiameter = reader.GetOrdinal("Diameter");
                    int idxPitchX = reader.GetOrdinal("PitchX");
                    int idxPitchY = reader.GetOrdinal("PitchY");
                    int idxPosX = reader.GetOrdinal("PosX");
                    int idxPosY = reader.GetOrdinal("PosY");
                    int idxDelay = reader.GetOrdinal("Delay");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new RecipeListModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Dxf_num = !reader.IsDBNull(idxDxfNum) ? reader.GetInt32(idxDxfNum) : 0,
                                Obj_num = !reader.IsDBNull(idxObjNum) ? reader.GetInt32(idxObjNum) : 0,
                                Path_type = !reader.IsDBNull(idxPathType) ? reader.GetInt32(idxPathType) : 0,
                                Diameter = !reader.IsDBNull(idxDiameter) ? reader.GetDouble(idxDiameter) : 0,
                                PitchX = !reader.IsDBNull(idxPitchX) ? reader.GetDouble(idxPitchX) : 0,
                                PitchY = !reader.IsDBNull(idxPitchY) ? reader.GetDouble(idxPitchY) : 0,
                                PosX = !reader.IsDBNull(idxPosX) ? reader.GetDouble(idxPosX) : 0,
                                PosY = !reader.IsDBNull(idxPosY) ? reader.GetDouble(idxPosY) : 0,
                                Delayms = !reader.IsDBNull(idxDelay) ? reader.GetInt32(idxDelay) : 0
                            };
                            rtnRecipeListModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Recipe_List資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                RecipeListDatas = new ObservableCollection<RecipeListModel>(rtnRecipeListModel);

                // StatisticsDatas
                var rtnStatisticsModel = new List<StatisticsModel>();
                commantText = "SELECT * FROM Statistics";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxValue = reader.GetOrdinal("Value");
                    int idxLimits = reader.GetOrdinal("Limits");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new StatisticsModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Value = !reader.IsDBNull(idxValue) ? reader.GetInt32(idxValue) : 0,
                                Limits = !reader.IsDBNull(idxLimits) ? reader.GetInt32(idxLimits) : 0
                            };
                            rtnStatisticsModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Statistics資料列錯誤", ex.Message, ""));
                        }
                    }
                }
                StatisticsDatas = new ObservableCollection<StatisticsModel>(rtnStatisticsModel);
            }
        }

        public bool ReloadMotionPosition()
        {
            bool rtn = true;
            var rtnMotionPositionsModel = new List<MotionPositionsModel>();
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commantText = "SELECT * FROM Motion_Positions";
                using (var command = new SQLiteCommand(commantText, connection))
                using (var reader = command.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxPosition_x = reader.GetOrdinal("Position_x");
                    int idxPosition_y = reader.GetOrdinal("Position_y");
                    int idxPosition_z = reader.GetOrdinal("Position_z");
                    int idxPosition_r = reader.GetOrdinal("Position_r");
                    int idxPosition_t1 = reader.GetOrdinal("Position_t1");
                    int idxType = reader.GetOrdinal("Type");
                    int idxDeletable = reader.GetOrdinal("deletable");
                    while (reader.Read())
                    {
                        try
                        {
                            var cell = new MotionPositionsModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Position_x = !reader.IsDBNull(idxPosition_x) ? reader.GetDouble(idxPosition_x) : 0,
                                Position_y = !reader.IsDBNull(idxPosition_y) ? reader.GetDouble(idxPosition_y) : 0,
                                Position_z = !reader.IsDBNull(idxPosition_z) ? reader.GetDouble(idxPosition_z) : 0,
                                Position_r = !reader.IsDBNull(idxPosition_r) ? reader.GetDouble(idxPosition_r) : 0,
                                Position_t1 = !reader.IsDBNull(idxPosition_t1) ? reader.GetDouble(idxPosition_t1) : 0,
                                Type = !reader.IsDBNull(idxType) ? reader.GetInt32(idxType) : 0,
                                Deletable = !reader.IsDBNull(idxDeletable) ? Convert.ToBoolean(reader.GetValue(idxDeletable)) : true
                            };
                            rtnMotionPositionsModel.Add(cell);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send(new LogMessage(LogSource.SYS, "讀取Motion_Positions資料列錯誤", ex.Message, ""));
                            rtn = false;
                        }
                    }
                }
            }
            MotionPositionsDatas = new ObservableCollection<MotionPositionsModel>(rtnMotionPositionsModel);
            return rtn;
        }

        public bool UpdateMotionPosition(MotionPositionsModel model)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = @"UPDATE Motion_Positions 
                                       SET Position_x = @Position_x, 
                                           Position_y = @Position_y, 
                                           Position_z = @Position_z, 
                                           Position_r = @Position_r, 
                                           Position_t1 = @Position_t1, 
                                           Type = @Type,
                                           Deletable = @Deletable
                                       WHERE Name = @Name";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@Position_x", model.Position_x);
                    command.Parameters.AddWithValue("@Position_y", model.Position_y);
                    command.Parameters.AddWithValue("@Position_z", model.Position_z);
                    command.Parameters.AddWithValue("@Position_r", model.Position_r);
                    command.Parameters.AddWithValue("@Position_t1", model.Position_t1);
                    command.Parameters.AddWithValue("@Type", model.Type);
                    command.Parameters.AddWithValue("@Name", model.Name ?? "");
                    command.Parameters.AddWithValue("@Deletable", model.Deletable ? 1 : 0);
                    try
                    {
                        command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "更新Motion_Positions資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        public bool InsertMotionPosition(MotionPositionsModel model)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = @"INSERT INTO Motion_Positions (Name, Position_x, Position_y, Position_z, Position_r, Position_t1, Type, Deletable) 
                                                   VALUES (@Name, @Position_x, @Position_y, @Position_z, @Position_r, @Position_t1, @Type, @Deletable)";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@Name", model.Name ?? "");
                    command.Parameters.AddWithValue("@Position_x", model.Position_x);
                    command.Parameters.AddWithValue("@Position_y", model.Position_y);
                    command.Parameters.AddWithValue("@Position_z", model.Position_z);
                    command.Parameters.AddWithValue("@Position_r", model.Position_r);
                    command.Parameters.AddWithValue("@Position_t1", model.Position_t1);
                    command.Parameters.AddWithValue("@Type", model.Type);
                    command.Parameters.AddWithValue("@Deletable", model.Deletable ? 1 : 0);
                    try
                    {
                        command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "寫入Motion_Positions資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        public bool DeleteMotionPosition(string name)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = @"DELETE FROM Motion_Positions WHERE Name = @Name
                                                                          AND (Deletable = 1)";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@Name", name ?? "");
                    try
                    {
                        int affected = command.ExecuteNonQuery();

                        if (affected == 0)
                        {
                            // 可能：1) 該 Name 不存在；2) 該列 Deletable=0（不可刪）
                            _Messenger?.Send(new LogMessage(
                                LogSource.SYS,
                                "刪除Motion_Positions資料列未執行",
                                $"未刪除任何資料列：Name='{name}' 不存在或 Deletable=0",
                                ""));
                            rtn = false;
                        }

                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "刪除Motion_Positions資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        public bool UpdateLaserSetting(LaserSettingModel model)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = @"UPDATE Laser_Setting 
                                       SET LaserPower = @LaserPower, 
                                           LaserEnergy = @LaserEnergy, 
                                           LaserRepetitionRate = @LaserRepetitionRate, 
                                           LaserPulseDuration = @LaserPulseDuration, 
                                           LaserTriggerType = @LaserTriggerType, 
                                           LaserBurstType = @LaserBurstType,
                                           LaserBurstCount = @LaserBurstCount,
                                           PfcFile = @PfcFile,
                                           AttnValue = @AttnValue,
                                           WaveLength = @WaveLength
                                       WHERE Name = @Name";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@LaserPower", model.LaserPower);
                    command.Parameters.AddWithValue("@LaserEnergy", model.LaserEnergy);
                    command.Parameters.AddWithValue("@LaserRepetitionRate", model.LaserRepetitionRate);
                    command.Parameters.AddWithValue("@LaserPulseDuration", model.LaserPulseDuration);
                    command.Parameters.AddWithValue("@LaserTriggerType", model.LaserTriggerType);
                    command.Parameters.AddWithValue("@LaserBurstType", model.LaserBurstType);
                    command.Parameters.AddWithValue("@LaserBurstCount", model.LaserBurstCount);
                    command.Parameters.AddWithValue("@PfcFile", model.PfcFile);
                    command.Parameters.AddWithValue("@AttnValue", model.AttnValue);
                    command.Parameters.AddWithValue("@WaveLength", model.WaveLength);
                    command.Parameters.AddWithValue("@Name", model.Name ?? "");
                    try
                    {
                        command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "更新Laser_Setting資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        public bool InsertLaserSetting(LaserSettingModel model)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = @"INSERT INTO Laser_Setting (Name, LaserPower, LaserEnergy, LaserRepetitionRate, LaserPulseDuration, LaserTriggerType, LaserBurstType, LaserBurstCount, PfcFile, AttnValue, WaveLength) 
                                                   VALUES (@Name, @LaserPower, @LaserEnergy, @LaserRepetitionRate, @LaserPulseDuration, @LaserBurstCount, @PfcFile, @AttnValue, @WaveLength)";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@Name", model.Name ?? "");
                    command.Parameters.AddWithValue("@LaserPower", model.LaserPower);
                    command.Parameters.AddWithValue("@LaserEnergy", model.LaserEnergy);
                    command.Parameters.AddWithValue("@LaserRepetitionRate", model.LaserRepetitionRate);
                    command.Parameters.AddWithValue("@LaserPulseDuration", model.LaserPulseDuration);
                    command.Parameters.AddWithValue("@LaserTriggerType", model.LaserTriggerType);
                    command.Parameters.AddWithValue("@LaserBurstType", model.LaserBurstType);
                    command.Parameters.AddWithValue("@LaserBurstCount", model.LaserBurstCount);
                    command.Parameters.AddWithValue("@PfcFile", model.PfcFile);
                    command.Parameters.AddWithValue("@AttnValue", model.AttnValue);
                    command.Parameters.AddWithValue("@WaveLength", model.WaveLength);
                    try
                    {
                        command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "寫入Laser_Setting資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        public bool UpdatePWMeasurement(PWMeasurementModel model)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = @"UPDATE PWMeasurement 
                                       SET StartPW = @StartPW, 
                                           EndPW = @EndPW, 
                                           IncrementalPW = @IncrementalPW, 
                                           EmittedTime = @EmittedTime, 
                                           MeasurementTime = @MeasurementTime, 
                                           PWLimits = @PWLimits,
                                           CoolingTime = @CoolingTime
                                       WHERE Name = @Name";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@StartPW", model.StartPW);
                    command.Parameters.AddWithValue("@EndPW", model.EndPW);
                    command.Parameters.AddWithValue("@IncrementalPW", model.IncrementalPW);
                    command.Parameters.AddWithValue("@EmittedTime", model.EmittedTime);
                    command.Parameters.AddWithValue("@MeasurementTime", model.MeasurementTime);
                    command.Parameters.AddWithValue("@PWLimits", model.PWLimits);
                    command.Parameters.AddWithValue("@CoolingTime", model.CoolingTime);
                    command.Parameters.AddWithValue("@Name", model.Name ?? "");
                    try
                    {
                        command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "更新PWMeasurement資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        public bool InsertPWMeasurement(PWMeasurementModel model)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = @"INSERT INTO PWMeasurement (Name, StartPW, EndPW, IncrementalPW, EmittedTime, MeasurementTime, PWLimits, CoolingTime) 
                                                   VALUES (@Name, @StartPW, @EndPW, @IncrementalPW, @EmittedTime, @MeasurementTime, @PWLimits, @CoolingTime)";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@Name", model.Name ?? "");
                    command.Parameters.AddWithValue("@StartPW", model.StartPW);
                    command.Parameters.AddWithValue("@EndPW", model.EndPW);
                    command.Parameters.AddWithValue("@IncrementalPW", model.IncrementalPW);
                    command.Parameters.AddWithValue("@EmittedTime", model.EmittedTime);
                    command.Parameters.AddWithValue("@MeasurementTime", model.MeasurementTime);
                    command.Parameters.AddWithValue("@PWLimits", model.PWLimits);
                    command.Parameters.AddWithValue("@CoolingTime", model.CoolingTime);
                    try
                    {
                        command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "寫入PWMeasurement資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        public bool DeleteDBSetting(string sqlDBName, string name)
        {
            bool rtn = true;
            using (var connection = new SQLiteConnection($"Data Source={_PathDat}"))
            {
                connection.Open();
                string commandText = $"DELETE FROM {sqlDBName} WHERE Name = @Name";
                using (var command = new SQLiteCommand(commandText, connection))
                {
                    command.Parameters.AddWithValue("@Name", name ?? "");
                    try
                    {
                        int affected = command.ExecuteNonQuery();

                        if (affected == 0)
                        {
                            // 可能：1) 該 Name 不存在；2) 該列 Deletable=0（不可刪）
                            _Messenger?.Send(new LogMessage(
                                LogSource.SYS,
                                $"刪除{sqlDBName}資料列未執行",
                                $"未刪除任何資料列：Name='{name}' 不存在或 Deletable=0",
                                ""));
                            rtn = false;
                        }

                    }
                    catch (Exception ex)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, $"刪除{sqlDBName}資料列錯誤", ex.Message, ""));
                        rtn = false;
                    }
                }
            }
            return rtn;
        }

        #region Fields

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
        private LaserControlModel _LaserControlVM;
        public bool IsLaserConnected => _LaserControlVM.IsConnected;

        DispatcherTimer _LaserControlPollingTimer;
        private bool _IsLaserControlPolling = false;
        private int _LaserPollIndex = 0;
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
        private EnergyMaxUserControlModel _EnergyMaxControlVM;

        private LogMessageControlModel _LogMessageControlModel;
        private MotionDashboardControlModel _MotionDashboardViewModel;
        private RecipeManagePageModel _RecipeManagePageModel;
        private RecipeEditorViewModel _RecipeEditorVM;

        private ErrorCodeAlertWindow _ErrorCodeAlertWindowSingleton;

        private ErrorCodeAlertWindowViewModel _ErrorCodeAlertWindowVM;
        public ErrorCodeAlertWindowViewModel ErrorCodeAlertWindowVM
        {
            get => _ErrorCodeAlertWindowVM;
            set 
            {               
                SetProperty(ref _ErrorCodeAlertWindowVM, value, nameof(ErrorCodeAlertWindowVM));
                OnPropertyChanged(nameof(ErrorCodeAlertWindowVM));
            }
        }
        private StatusAlertWindowViewModel _StatusAlertWindowVM;
        public StatusAlertWindowViewModel StatusAlertWindowVM
        {
            get => _StatusAlertWindowVM;
            set
            {
                SetProperty(ref _StatusAlertWindowVM, value, nameof(StatusAlertWindowVM));
                OnPropertyChanged(nameof(StatusAlertWindowVM));
            }
        }

        private RemoteControlModel _RCMModel;

        DispatcherTimer _RemoteControlPollingTimer;
        private bool _IsRemoteControlPolling = false;

        private bool _IsRemoteControlOpend = false;
        public bool IsRemoteControlOpend
        {
            get => _IsRemoteControlOpend;
            set
            {
                SetProperty(ref _IsRemoteControlOpend, value);
                OnPropertyChanged(nameof(IsRemoteControlOpend));
            }
        }

        private string _RemoteControlStatus = string.Empty;
        public string RemoteControlStatus
        {
            get => _RemoteControlStatus;
            set
            {
                SetProperty(ref _RemoteControlStatus, value);
                OnPropertyChanged(nameof(RemoteControlStatus));
            }
        }

        private bool _FlowControlAbort = false;
        private bool _FlowControlRunningAbort = false;
        private TaskFlowControl _FlowControl;
        private CancellationTokenSource _flowControlCts = new CancellationTokenSource();
        public CancellationToken FlowControlToken => _flowControlCts.Token;
        public IEnumerable<IDeviceTask> PendingTasks => _FlowControl.PendingTasks;

        private ObservableCollection<string> _FlowControlHistory = new ObservableCollection<string>();
        public ObservableCollection<string> FlowControlHistory
        {
            get => _FlowControlHistory;
            set
            {
                SetProperty(ref _FlowControlHistory, value);
                OnPropertyChanged(nameof(FlowControlHistory));
            }
        }

        private int _SelectedIndexFlowControlHistory = 0;
        public int SelectedIndexFlowControlHistory
        {
            get => _SelectedIndexFlowControlHistory;
            set
            {
                SetProperty(ref _SelectedIndexFlowControlHistory, value);
                OnPropertyChanged(nameof(SelectedIndexFlowControlHistory));
            }
        }

        private bool _IsBusy = false;
        public bool IsBusy
        {
            get => _IsBusy;
            set
            {
                SetProperty(ref _IsBusy, value);
                OnPropertyChanged(nameof(IsBusy));
            }
        }
        private DateTime _LastBusyTimeStamp = DateTime.Now;

        private double _TaskProgress = 0;
        public double TaskProgress
        {
            get => _TaskProgress;
            set
            {
                SetProperty(ref _TaskProgress, value > 100 ? 100 : value);
                OnPropertyChanged(nameof(TaskProgress));
            }
        }

        private DateTime? _taskStartTime;
        private DispatcherTimer _taskTimer;
        private TimeSpan _taskElapsed = TimeSpan.Zero;
        public string TaskElapsedTimeString
        {
            get
            {
                var t = _taskElapsed;
                return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";
            }
        }

        DispatcherTimer _CheckMachineStatusTimer;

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
        public int UserMode
        {
            get => _UserMode;
            set
            {
                SetProperty(ref _UserMode, value);
                OnPropertyChanged(nameof(UserMode));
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

        private LoginWindowViewModel _LoginWindowVM;
        public LoginWindowViewModel LoginWindowVM
        {
            get => _LoginWindowVM;
            set
            {
                SetProperty(ref _LoginWindowVM, value);
                OnPropertyChanged(nameof(LoginWindowVM));
            }
        }

        /// <summary>
        /// 根據目前 UserMode 從 AuthorityByUserLevelDatas 取得指定項目的 Enabled 狀態。
        /// UserMode: 0 = Admin, 1 = Engineer, 2 = Operator
        /// </summary>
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


        /// <summary>
        /// 根據目前 UserMode 從 AuthorityByUserLevelDatas 取得指定項目的 Visible 狀態。
        /// UserMode: 0 = Admin, 1 = Engineer, 2 = Operator
        /// </summary>
        private bool GetVisibledByUserMode(string item)
        {
            var auth = AuthorityByUserLevelDatas.FirstOrDefault(x => x.Item == item);
            if (auth == null) return false;
            return auth.Visible;
        }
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

        private bool _IsEngStageSubPageDeleteEnabled = true;
        public bool IsEngStageSubPageDeleteEnabled
        {
            get => _IsEngStageSubPageDeleteEnabled;
            set
            {
                SetProperty(ref _IsEngStageSubPageDeleteEnabled, value);
                OnPropertyChanged(nameof(IsEngStageSubPageDeleteEnabled));
            }
        }

        private bool _IsZAxisEnabled = false;
        public bool IsZAxisEnabled
        {
            get => _IsZAxisEnabled;
            set
            {
                SetProperty(ref _IsZAxisEnabled, value);
                OnPropertyChanged(nameof(IsZAxisEnabled));
            }
        }

        private bool _IsMotorHomeAxisXBuffer = false;
        private bool _IsMotorHomeAxisYBuffer = false;

        #region Serial Control

        DispatcherTimer _serialPollingTimer;

        private SerialControlService _SerialControl = new SerialControlService();
        public SerialControlService SerialControlService 
        { 
            get => _SerialControl;
            set
            {
                SetProperty(ref _SerialControl, value);
                OnPropertyChanged(nameof(SerialControlService));
            }
        }

        private SerialConfig _SerialConfig = new SerialConfig();
        public SerialConfig SerialConfig
        {
            get => _SerialConfig;
            set
            {
                SetProperty(ref _SerialConfig, value);
                OnPropertyChanged(nameof(SerialConfig));
            }
        }

        private bool _IsSerialPolling = false;

        private bool _IsSerialControlOpend = false;
        public bool IsSerialControlOpend
        {
            get => _IsSerialControlOpend;
            set
            {
                SetProperty(ref _IsSerialControlOpend, value);
                OnPropertyChanged(nameof(IsSerialControlOpend));
            }
        }

        private bool _IsNeedReconnect = true;
        public bool IsNeedReconnect
        {
            get => _IsNeedReconnect;
            set
            {
                SetProperty(ref _IsNeedReconnect, value);
                OnPropertyChanged(nameof(IsNeedReconnect));
            }
        }

        private ObservableCollection<int> _SerialControlIDs = new ObservableCollection<int>();
        private ObservableCollection<SerialControlPaserModels> _SerialControlValues = new ObservableCollection<SerialControlPaserModels>();
        public ObservableCollection<SerialControlPaserModels> SerialControlValues
        {
            get => _SerialControlValues;
            set
            {
                SetProperty(ref _SerialControlValues, value);
                OnPropertyChanged(nameof(SerialControlValues));
            }
        }

        private ObservableCollection<SerialControlPaserModels> _LaserControlValues = new ObservableCollection<SerialControlPaserModels>();
        public ObservableCollection<SerialControlPaserModels> LaserControlValues
        {
            get => _LaserControlValues;
            set
            {
                SetProperty(ref _LaserControlValues, value);
                OnPropertyChanged(nameof(LaserControlValues));
            }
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

        private AcsControllerService _AcsControllerService;

        void PegHandler(object s, PegEventArgs e)
        {
            //_ = onPegAsync?.Invoke(e.PointIndex); // fire-and-forget
            Debug.WriteLine($"fire-and-forget");
        }

        private MappingModel _MappingModel;
        private double _Mapping2D_StartX = 40.704;
        private double _Mapping2D_StartY = 140.340;
        private double _Mapping2D_PitchX = 15;
        private double _Mapping2D_PitchY = 15;
        private int _Mapping2D_CountX = 21;
        private int _Mapping2D_CountY = 21;
        public double Mapping2D_StartX
        {
            get => _Mapping2D_StartX;
            set
            {
                SetProperty(ref _Mapping2D_StartX, value);
                OnPropertyChanged(nameof(Mapping2D_StartX));
            }
        }
        public double Mapping2D_StartY
        {
            get => _Mapping2D_StartY;
            set
            {
                SetProperty(ref _Mapping2D_StartY, value);
                OnPropertyChanged(nameof(Mapping2D_StartY));
            }
        }
        public double Mapping2D_PitchX
        {
            get => _Mapping2D_PitchX;
            set
            {
                SetProperty(ref _Mapping2D_PitchX, value);
                OnPropertyChanged(nameof(Mapping2D_PitchX));
            }
        }
        public double Mapping2D_PitchY
        {
            get => _Mapping2D_PitchY;
            set
            {
                SetProperty(ref _Mapping2D_PitchY, value);
                OnPropertyChanged(nameof(Mapping2D_PitchY));
            }
        }
        public int Mapping2D_CountX
        {
            get => _Mapping2D_CountX;
            set
            {
                SetProperty(ref _Mapping2D_CountX, value);
                OnPropertyChanged(nameof(Mapping2D_CountX));
            }
        }
        public int Mapping2D_CountY
        {
            get => _Mapping2D_CountY;
            set
            {
                SetProperty(ref _Mapping2D_CountY, value);
                OnPropertyChanged(nameof(Mapping2D_CountY));
            }
        }

        private ObservableCollection<string> _Mapping2D_ZoneList = new ObservableCollection<string>();
        public ObservableCollection<string> Mapping2D_ZoneList
        {
            get => _Mapping2D_ZoneList;
            set
            {
                SetProperty(ref _Mapping2D_ZoneList, value);
                OnPropertyChanged(nameof(Mapping2D_ZoneList));
            }
        }

        private int _Mapping2D_ZoneListSelectedIndex = -1;
        public int Mapping2D_ZoneListSelectedIndex
        {
            get => _Mapping2D_ZoneListSelectedIndex;
            set
            {
                SetProperty(ref _Mapping2D_ZoneListSelectedIndex, value);
                OnPropertyChanged(nameof(Mapping2D_ZoneListSelectedIndex));
            }
        }

        private int _Mapping2D_Current_Row = 0;
        private int _Mapping2D_Current_Col = 0;
        public int Mapping2D_Current_Row
        {
            get => _Mapping2D_Current_Row;
            set
            {
                SetProperty(ref _Mapping2D_Current_Row, value);
                OnPropertyChanged(nameof(Mapping2D_Current_Row));
            }
        }
        public int Mapping2D_Current_Col
        {
            get => _Mapping2D_Current_Col;
            set
            {
                SetProperty(ref _Mapping2D_Current_Col, value);
                OnPropertyChanged(nameof(Mapping2D_Current_Col));
            }
        }

        private bool _Mapping2D_MapStart_Act_CanPre = false;
        private bool _Mapping2D_MapStart_Act_CanAbort = false;
        private bool _Mapping2D_MapStart_Act_CanNext = false;
        private bool _HaltMapping2DProcess = false;
        public bool Mapping2D_MapStart_Act_CanPre
        {
            get => _Mapping2D_MapStart_Act_CanPre;
            set
            {
                SetProperty(ref _Mapping2D_MapStart_Act_CanPre, value);
                OnPropertyChanged(nameof(Mapping2D_MapStart_Act_CanPre));
            }
        }
        public bool Mapping2D_MapStart_Act_CanAbort
        {
            get => _Mapping2D_MapStart_Act_CanAbort;
            set
            {
                SetProperty(ref _Mapping2D_MapStart_Act_CanAbort, value);
                OnPropertyChanged(nameof(Mapping2D_MapStart_Act_CanAbort));
            }
        }
        public bool Mapping2D_MapStart_Act_CanNext
        {
            get => _Mapping2D_MapStart_Act_CanNext;
            set
            {
                SetProperty(ref _Mapping2D_MapStart_Act_CanNext, value);
                OnPropertyChanged(nameof(Mapping2D_MapStart_Act_CanNext));
            }
        }
        public bool HaltMapping2DProcess
        {
            get => _HaltMapping2DProcess;
            set
            {
                SetProperty(ref _HaltMapping2DProcess, value);
                OnPropertyChanged(nameof(HaltMapping2DProcess));
            }
        }

        private string _Mapping2D_Current_Msg = "";
        public string Mapping2D_Current_Msg
        {
            get => _Mapping2D_Current_Msg;
            set
            {
                SetProperty(ref _Mapping2D_Current_Msg, value);
                OnPropertyChanged(nameof(Mapping2D_Current_Msg));
            }
        }

        private ObservableCollection<MotionSettingModel> _MotionStatus = new ObservableCollection<MotionSettingModel>();
        public ObservableCollection<MotionSettingModel> MotionStatus
        {
            get => _MotionStatus;
            set
            {
                SetProperty(ref _MotionStatus, value);
                OnPropertyChanged(nameof(MotionStatus));
            }
        }

        private ObservableCollection<MotionPositionsModel> _MotionPositionData = new ObservableCollection<MotionPositionsModel>();
        public ObservableCollection<MotionPositionsModel> MotionPositionData
        {
            get => _MotionPositionData;
            set
            {
                SetProperty(ref _MotionPositionData, value);
                OnPropertyChanged(nameof(MotionPositionData));
            }
        }

        private string _MotionToolLastMotion = string.Empty;
        public string MotionToolLastMotion
        {
            get => _MotionToolLastMotion;
            set
            {
                SetProperty(ref _MotionToolLastMotion, value);
                OnPropertyChanged(nameof(MotionToolLastMotion));
            }
        }

        public RelayCommand EngStageGoCommand { get; private set; }

        #endregion

        #region Digital IOControl

        private IIOControl _IOControl;
        private IOManager _IOManager = new IOManager();
        private string _IOCardName = "DemoDevice,BID#0";//"PCIE-1756H,BID#0";
        private int _IntervalTime = 100; // 預設輪詢間隔時間 ms
        public IOManager IOManager
        {
            get => _IOManager;
            set
            {
                SetProperty(ref _IOManager, value);
                OnPropertyChanged(nameof(IOManager));
            }
        }

        public IOControlPCIE1756H IOControlPCIE1756H
        {
            get { return IOManager.Get("PCIE-1756H") as IOControlPCIE1756H; }
        }
        public int IntervalTime { get => _IntervalTime; set { _IntervalTime = value; OnPropertyChanged(nameof(IntervalTime)); } }

        public string IOCardName { get => _IOCardName; set { _IOCardName = value; OnPropertyChanged(nameof(IOCardName)); } }

        private ObservableCollection<DioSettingModel> _DIPorts = new ObservableCollection<DioSettingModel>();
        public ObservableCollection<DioSettingModel> DIPorts
        {
            get => _DIPorts;
            set
            {
                SetProperty(ref _DIPorts, value);
                OnPropertyChanged(nameof(DIPorts));
            }
        }

        private ObservableCollection<DioSettingModel> _DOPorts = new ObservableCollection<DioSettingModel>();
        public ObservableCollection<DioSettingModel> DOPorts
        {
            get
            {
                if (_DOPorts.Count > 3)
                {
                    if (null != AlertTowerUserControlModel)
                    {
                        AlertTowerUserControlModel.IsRedLightOn = _DOPorts[0].Value;
                        AlertTowerUserControlModel.IsYellowLightOn = _DOPorts[1].Value;
                        AlertTowerUserControlModel.IsGreenLightOn = _DOPorts[2].Value;
                    }
                }
                return _DOPorts;
            }
            set
            {
                SetProperty(ref _DOPorts, value);
                OnPropertyChanged(nameof(DOPorts));
            }
        }

        private ObservableCollection<DioSettingModel> _DIOFlags = new ObservableCollection<DioSettingModel>();
        public ObservableCollection<DioSettingModel> DIOFlags
        {
            get => _DIOFlags;
            set
            {
                SetProperty(ref _DIOFlags, value);
                OnPropertyChanged(nameof(DIOFlags));
            }
        }

        private string _IOControlInputHeader = "DIGITAL INOUT";
        private string _IOControlOutputHeader = "DIGITAL OUTPUT";
        public string IOControlInputHeader { get => _IOControlInputHeader; set { _IOControlInputHeader = value; OnPropertyChanged(nameof(IOControlInputHeader)); } }
        public string IOControlOutputHeader { get => _IOControlOutputHeader; set { _IOControlOutputHeader = value; OnPropertyChanged(nameof(IOControlOutputHeader)); } }

        #endregion

        #region Vision

        private bool _UseSupprtLine = true;
        public bool UseSupprtLine
        {
            get => _UseSupprtLine;
            set
            {
                _UseSupprtLine = value;
                OnPropertyChanged(nameof(UseSupprtLine));
                if (null != VisionControlVM) VisionControlVM.UseSupportLine = value;
            }
        }

        private double _VisionSharpness = 0.0;
        public double VisionSharpness
        {
            get => _VisionSharpness;
            set
            {
                _VisionSharpness = value;
                OnPropertyChanged(nameof(VisionSharpness));
            }
        }

        private int _VisionMouseX = 0;
        private int _VisionMouseY = 0;
        public int VisionMouseX
        {
            get => _VisionMouseX;
            set
            {
                _VisionMouseX = value;
                OnPropertyChanged(nameof(VisionMouseX));
            }
        }
        public int VisionMouseY
        {
            get => _VisionMouseY;
            set
            {
                _VisionMouseY = value;
                OnPropertyChanged(nameof(VisionMouseY));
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

        public bool IsVisionControlConnected => null != VisionControlVM && VisionControlVM.IsConnected;


        private bool _UseEagleView = false;
        public bool UseEagleView
        {
            get => _UseEagleView;
            set
            {
                _UseEagleView = value;
                OnPropertyChanged(nameof(UseEagleView));
            }
        }

        private bool _UseBeamView = false;
        public bool UseBeamView
        {
            get => _UseBeamView;
            set
            {
                _UseBeamView = value;
                OnPropertyChanged(nameof(UseBeamView));
            }
        }

        private bool _ViewLaserControl = false;
        public bool ViewLaserControl
        {
            get => _ViewLaserControl;
            set
            {
                _ViewLaserControl = value;
                OnPropertyChanged(nameof(ViewLaserControl));
                OnPropertyChanged(nameof(ViewLaserMeasurement));
            }
        }

        private bool _ViewLaserMeasurement = true;
        public bool ViewLaserMeasurement
        {
            get => _ViewLaserMeasurement;
            set
            {
                _ViewLaserMeasurement = value;
                OnPropertyChanged(nameof(ViewLaserControl));
                OnPropertyChanged(nameof(ViewLaserMeasurement));
            }
        }

        public RealSenseControlModel RealSenseControlVM
        {
            get => _RealSenseControlVM;
            set
            {
                _RealSenseControlVM = value;
                OnPropertyChanged(nameof(RealSenseControlVM));
            }
        }

        public bool IsRealsenseConnected => null != RealSenseControlVM && RealSenseControlVM.IsConnected;

        public bool IsLightControlConnected => null != OPTLightControlModel && OPTLightControlModel.IsConnected;

        private string _LighControlIPAddress = "127.0.0.1";
        public string LighControlIPAddress { get => _LighControlIPAddress; set { _LighControlIPAddress = value; OnPropertyChanged(nameof(LighControlIPAddress)); } }

        public OPTLightControlModel OPTLightControlModel
        {
            get => _OPTLightControlModel;
            set
            {
                _OPTLightControlModel = value;
                OnPropertyChanged(nameof(OPTLightControlModel));
            }
        }

        private int _LighControlChannelCount = 4;
        public int LighControlChannelCount { get => _LighControlChannelCount; set { _LighControlChannelCount = value; OnPropertyChanged(nameof(LighControlChannelCount)); } }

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

        private string _PathDat = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","superbcon.dat");
        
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
        public ObservableCollection<AccountModel> AccountDatas { get => _AccountDatas; set { _AccountDatas = value; OnPropertyChanged(nameof(AccountDatas)); } }
        public ObservableCollection<AuthorityByUserLevelModel> AuthorityByUserLevelDatas { get => _AuthorityByUserLevelDatas; set { _AuthorityByUserLevelDatas = value; OnPropertyChanged(nameof(AuthorityByUserLevelDatas)); } }
        public ObservableCollection<LCIGalvoControlModel> LCIGalvoControlDatas { get => _LCIGalvoControlDatas; set { _LCIGalvoControlDatas = value; OnPropertyChanged(nameof(LCIGalvoControlDatas)); } }
        public ObservableCollection<LaserSettingModel> LaserSettingDatas { get => _LaserSettingDatas; set { _LaserSettingDatas = value; OnPropertyChanged(nameof(LaserSettingDatas)); } }
        
        public ObservableCollection<PWMeasurementModel> PWMeasurementDatas { get => _PWMeasurementDatas; set { _PWMeasurementDatas = value; OnPropertyChanged(nameof(PWMeasurementDatas)); } }
        public ObservableCollection<DioSettingModel> DioSettingDatas { get => _DioSettingDatas; set { _DioSettingDatas = value; OnPropertyChanged(nameof(DioSettingDatas)); } }
        public ObservableCollection<ErrorListModel> ErrorListDatas { get => _ErrorListDatas; set { _ErrorListDatas = value; OnPropertyChanged(nameof(ErrorListDatas)); } }
        public ObservableCollection<GaugeLimitModel> GaugeLimitDatas { get => _GaugeLimitDatas; set { _GaugeLimitDatas = value; OnPropertyChanged(nameof(GaugeLimitDatas)); } }
        public ObservableCollection<MotionPositionsModel> MotionPositionsDatas { get => _MotionPositionsDatas; set { _MotionPositionsDatas = value; OnPropertyChanged(nameof(MotionPositionsDatas)); } }
        public ObservableCollection<MotionSettingModel> MotionSettingDatas { get => _MotionSettingDatas; set { _MotionSettingDatas = value; OnPropertyChanged(nameof(MotionSettingDatas)); } }
        public ObservableCollection<RecipeListModel> RecipeListDatas { get => _RecipeListDatas; set { _RecipeListDatas = value; OnPropertyChanged(nameof(RecipeListDatas)); } }
        public ObservableCollection<StatisticsModel> StatisticsDatas { get => _StatisticsDatas; set { _StatisticsDatas = value; OnPropertyChanged(nameof(StatisticsDatas)); } }

        private PWMeasurementModel _SelectedPWMeasurement;
        public PWMeasurementModel SelectedPWMeasurement
        {
            get => _SelectedPWMeasurement;
            set
            {
                SetProperty(ref _SelectedPWMeasurement, value);
                OnPropertyChanged(nameof(SelectedPWMeasurement));
            }
        }

        private MotionPositionsModel _SelectedMotionPosition;
        public MotionPositionsModel SelectedMotionPosition
        {
            get => _SelectedMotionPosition;
            set
            {
                SetProperty(ref _SelectedMotionPosition, value);
                OnPropertyChanged(nameof(SelectedMotionPosition));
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
            set
            {
                SetProperty(ref _DXFVM, value);
                OnPropertyChanged(nameof(DXFVM));
            }
        }

        private ObservableCollection<DxfPathInfo> _DXFSegmentsListItems = new ObservableCollection<DxfPathInfo>();
        public ObservableCollection<DxfPathInfo> DXFSegmentsListItems
        {
            get => _DXFSegmentsListItems;
            set
            {
                SetProperty(ref _DXFSegmentsListItems, value);
                OnPropertyChanged(nameof(DXFSegmentsListItems));
            }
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
                    OnPropertyChanged(nameof(SelectedDXFSegment));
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
        public string SelectedDXFSegmentName { get => _SelectedDXFSegmentName; set { _SelectedDXFSegmentName = value; OnPropertyChanged(nameof(SelectedDXFSegmentName)); } }

        private double _SelectedDXFSegmentOffsetX = 0;
        private double _SelectedDXFSegmentOffsetY = 0;
        public double SelectedDXFSegmentOffsetX { get => _SelectedDXFSegmentOffsetX; set { _SelectedDXFSegmentOffsetX = value; OnPropertyChanged(nameof(SelectedDXFSegmentOffsetX)); } }
        public double SelectedDXFSegmentOffsetY { get => _SelectedDXFSegmentOffsetY; set { _SelectedDXFSegmentOffsetY = value; OnPropertyChanged(nameof(SelectedDXFSegmentOffsetY)); } }
        
        private string _SelectedLaserControlItem;
        public string SelectedLaserControlItem
        {
            get => _SelectedLaserControlItem;
            set
            {
                SetProperty(ref _SelectedLaserControlItem, value);
                OnPropertyChanged(nameof(SelectedLaserControlItem));
            }
        }
        private int _SelectedLaserControlIndex = 0;
        public int SelectedLaserControlIndex
        {
            get => _SelectedLaserControlIndex;
            set
            {
                SetProperty(ref _SelectedLaserControlIndex, value);
                OnPropertyChanged(nameof(SelectedLaserControlIndex));
            }
        }

        private LaserSettingModel _SelectedLaserSettingItem;
        public LaserSettingModel SelectedLaserSettingItem
        {
            get => _SelectedLaserSettingItem;
            set
            {
                SetProperty(ref _SelectedLaserSettingItem, value);
                OnPropertyChanged(nameof(SelectedLaserSettingItem));
            }
        }

        private double _LaserCurrentEnergy = 0.0;
        public double LaserCurrentEnergy
        {
            get => _LaserCurrentEnergy;
            set
            {
                SetProperty(ref _LaserCurrentEnergy, value);
                OnPropertyChanged(nameof(LaserCurrentEnergy));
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
            set
            {
                SetProperty(ref _RecipeList, value);
                OnPropertyChanged(nameof(RecipeList));
            }
        }

        private string _SelectedRecipeItem;
        public string SelectedRecipeItem
        {
            get => _SelectedRecipeItem;
            set
            {
                SetProperty(ref _SelectedRecipeItem, value);
                OnPropertyChanged(nameof(SelectedRecipeItem));
            }
        }

        private ObservableCollection<string> _PFCFileList = new ObservableCollection<string>();
        public ObservableCollection<string> PFCFileList
        {
            get => _PFCFileList;
            set
            {
                SetProperty(ref _PFCFileList, value);
                OnPropertyChanged(nameof(PFCFileList));
            }
        }

        private string _SelectedPFCFileItem;
        public string SelectedPFCFileItem
        {
            get => _SelectedPFCFileItem;
            set
            {
                SetProperty(ref _SelectedPFCFileItem, value);
                OnPropertyChanged(nameof(SelectedPFCFileItem));
                LoadLaserSettingPFC(_SelectedPFCFileItem, 1);
            }
        }

        private void LoadLaserSettingPFC(string fileName, int targetIndex)
        {
            if (!string.IsNullOrWhiteSpace(fileName))
                LoadPFCFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports", fileName), targetIndex);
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
                if (string.IsNullOrWhiteSpace(PathDFCFile) || !System.IO.File.Exists(PathDFCFile))
                    return;

                var points = new ObservableCollection<DataPoint>();
                var lines = System.IO.File.ReadAllLines(PathDFCFile, Encoding.UTF8);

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
                switch(targetIndex)
                {
                    case 0: default:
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

        private string _PFCFileName = string.Empty;
        public string PFCFileName
        {
            get => _PFCFileName;
            set
            {
                SetProperty(ref _PFCFileName, value);
                OnPropertyChanged(nameof(PFCFileName));
            }
        }

        public PlotModel PFCPlotModel { get; set; }

        public PlotModel PFCPlotModel_Home { get; set; }

        public LineSeries PFCSeries { get; set; }

        public LineSeries PFCSeries_Home { get; set; }

        public void UpdateAllCharts(int targetIndex)
        {
            switch (targetIndex)
            {
                case 0: default:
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

        private double _CurrentAttenValue = 0.0;
        public double CurrentAttenValue
        {
            get => _CurrentAttenValue;
            set
            {
                SetProperty(ref _CurrentAttenValue, value);
                OnPropertyChanged(nameof(CurrentAttenValue));
            }
        }

        private ObservableCollection<DataPoint> _PFCDataSeries = new ObservableCollection<DataPoint>();
        public ObservableCollection<DataPoint> PFCDataSeries
        {
            get => _PFCDataSeries;
            set
            {
                SetProperty(ref _PFCDataSeries, value);
                OnPropertyChanged(nameof(PFCDataSeries));
            }
        }

        private ObservableCollection<DataPoint> _PFCDataSeries_Home = new ObservableCollection<DataPoint>();
        public ObservableCollection<DataPoint> PFCDataSeries_Home
        {
            get => _PFCDataSeries_Home;
            set
            {
                SetProperty(ref _PFCDataSeries_Home, value);
                OnPropertyChanged(nameof(PFCDataSeries_Home));
            }
        }

        private double GetInternalDifference_Linear(double targetx, double x1, double y1, double x2, double y2, double condYMin = 0, double condYMax = 100)
        {
            if (x2 == x1)
                return y1;
            double rtn = y1 + (y2 - y1) * (targetx - x1) / (x2 - x1);
            if (rtn < condYMin) return condYMin;
            if (rtn > condYMax) return condYMax;
            return rtn;
        }

        public PlotModel PointSensorPlotModel { get; set; }
        public LineSeries PointSensorSeries { get; set; }

        #endregion

        #endregion

        #region Properties

        public event Action<string> OnDxfCanvasesUpdated;

        public double AddtoChuckOffsetX { get => _AddtoChuckOffsetX; set { _AddtoChuckOffsetX = Math.Round(value, 3); OnPropertyChanged(nameof(AddtoChuckOffsetX)); } }
        public double AddtoChuckOffsetY { get => _AddtoChuckOffsetY; set { _AddtoChuckOffsetY = Math.Round(value, 3); OnPropertyChanged(nameof(AddtoChuckOffsetY)); } }
        public double LastAddtoChuckOffsetX
        {
            get => _lastAddtoChuckOffsetX;
            set 
            { 
                SetProperty(ref _lastAddtoChuckOffsetX, Math.Round(value, 3));
                OnPropertyChanged(nameof(LastAddtoChuckOffsetX));
            } 
        }
        public double LastAddtoChuckOffsetY { get => _lastAddtoChuckOffsetY; set { _lastAddtoChuckOffsetY = Math.Round(value, 3); OnPropertyChanged(nameof(LastAddtoChuckOffsetY)); } }

        public int DXF_Count_Max
        {
            get => _DXF_Count_Max;
            set
            {
                SetProperty(ref _DXF_Count_Max, value);
                OnPropertyChanged(nameof(DXF_Count_Max));
            }
        }

        public ObservableCollection<DxfCanvasUserControlModel> DXFControlList
        {
            get => _DXFControlList;
            set
            {
                SetProperty(ref _DXFControlList, value);
                OnPropertyChanged(nameof(DXFControlList));
                SelectedDXFControl = _DXFControlList.LastOrDefault();
            }
        }

        public ObservableCollection<RecipeManager> RecipeManagerList
        {
            get => _RecipeManagerList;
            set
            {
                SetProperty(ref _RecipeManagerList, value);
                OnPropertyChanged(nameof(RecipeManagerList));
            }
        }

        public RecipeManager CurrentRecipeManager => RecipeManagerList.FirstOrDefault();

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
                OnPropertyChanged(nameof(SelectedDXFControl));
            }
        }

        public AlertTowerControlModel AlertTowerUserControlModel
        {
            get => _AlertTowerUserControlModel;
            set
            {
                SetProperty(ref _AlertTowerUserControlModel, value);
                OnPropertyChanged(nameof(AlertTowerUserControlModel));
            }
        }

        public ClockControlModel ClockControlModel
        {
            get => _ClockClockUserControlModel;
            set
            {
                SetProperty(ref _ClockClockUserControlModel, value);
                OnPropertyChanged(nameof(ClockControlModel));
            }
        }

        public MotionDashboardControlModel MotionDashboardViewModel
        {
            get => _MotionDashboardViewModel;
            set
            {
                SetProperty(ref _MotionDashboardViewModel, value);
                OnPropertyChanged(nameof(MotionDashboardViewModel));
            }
        }

        public ACS.SPiiPlusNET.Axis AxisX => MotionDashboardViewModel.AxisX;
        public ACS.SPiiPlusNET.Axis AxisY => MotionDashboardViewModel.AxisY;
        public ACS.SPiiPlusNET.Axis AxisZ => MotionDashboardViewModel.AxisZ;
        public ACS.SPiiPlusNET.Axis AxisR => MotionDashboardViewModel.AxisR;
        public ACS.SPiiPlusNET.Axis AxisT1 => MotionDashboardViewModel.AxisT1;
        public ACS.SPiiPlusNET.Axis AxisT2 => MotionDashboardViewModel.AxisT2;

        public LaserControlModel LaserControlVM
        {
            get => _LaserControlVM;
            set
            {
                SetProperty(ref _LaserControlVM, value);
                OnPropertyChanged(nameof(LaserControlVM));
            }
        }

        public BeamViewUserControlModel BeamViewControlVM
        {
            get => _BeamViewControlVM;
            set
            {
                SetProperty(ref _BeamViewControlVM, value);
                OnPropertyChanged(nameof(BeamViewControlVM));
                OnPropertyChanged(nameof(BeamViewImageSource));
                OnPropertyChanged(nameof(BeamViewFileName));
                OnPropertyChanged(nameof(BeamViewFileDateTime));
            }
        }

        public WriteableBitmap BeamViewImageSource
        {
            get => _BeamViewControlVM.BeamViewImageSource;
        }

        public string BeamViewFileName
        {
            get => BeamViewControlVM.ProfileImageName;
        }

        public string BeamViewFileDateTime
        {
            get
            {
                if (System.IO.File.Exists(_BeamViewControlVM.DefaultProfileImagePath))
                {
                    return System.IO.File.GetLastWriteTime(_BeamViewControlVM.DefaultProfileImagePath).ToString("yyyy/MM/dd HH:mm:ss");
                }
                else return "N/A";
            }
        }

        public EnergyMaxUserControlModel EnergyMaxControlVM
        {
            get => _EnergyMaxControlVM;
            set
            {
                SetProperty(ref _EnergyMaxControlVM, value);
                OnPropertyChanged(nameof(EnergyMaxControlVM));
            }
        }

        public LogMessageControlModel LogMessageControlModel
        {
            get => _LogMessageControlModel;
            set
            {
                SetProperty(ref _LogMessageControlModel, value);
                OnPropertyChanged(nameof(LogMessageControlModel));
            }
        }

        public RecipeManagePageModel RecipeManagePageVM
        {
            get => _RecipeManagePageModel;
            set
            {
                SetProperty(ref _RecipeManagePageModel, value);
                OnPropertyChanged(nameof(RecipeManagePageVM));
                OnPropertyChanged(nameof(RecipeFileName));
            }
        }

        public RecipeEditorViewModel RecipeEditorVM
        {
            get => _RecipeEditorVM;
            set
            {
                SetProperty(ref _RecipeEditorVM, value);
                OnPropertyChanged(nameof(RecipeEditorVM));
            }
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
        public string TempText { get => _TempText; set { _TempText = value; OnPropertyChanged(nameof(TempText)); } }
        public int TabMainSelectedIndex
        { 
            get => _TabMainSelectedIndex; 
            set 
            { 
                SetProperty(ref _TabMainSelectedIndex, value);
                OnPropertyChanged(nameof(TabMainSelectedIndex));

                if (value == 0)
                    _LaserControlPollingTimer?.Start();
                else
                    _LaserControlPollingTimer?.Stop();
            }
        }

        public int TabEngSelectedIndex { get => _TabEngSelectedIndex; set { SetProperty(ref _TabEngSelectedIndex, value, nameof(TabEngSelectedIndex)); } }
        public string DxfFilePath { get => _DxfFilePath; set { SetProperty(ref _DxfFilePath, value, nameof(DxfFilePath)); } }
        public string DxfTempFilePath { get => _DxfTempFilePath; set { SetProperty(ref _DxfTempFilePath, value, nameof(DxfTempFilePath)); } }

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
                    OnPropertyChanged(nameof(RecipeFileName));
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
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Wait, "Wait", "", 0, "", 5000));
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

        private PageEnum _SelectedPage = PageEnum.Home;
        public PageEnum SelectedPage { get => _SelectedPage; set { _SelectedPage = value; OnPropertyChanged(nameof(SelectedPage)); } }

        private EngSubPageEnum _SelectedEngSubPage = EngSubPageEnum.MotionController;
        public EngSubPageEnum SelectedEngSubPage 
        { 
            get => _SelectedEngSubPage; 
            set 
            {
                SetProperty(ref _SelectedEngSubPage, value);
                OnPropertyChanged(nameof(SelectedEngSubPage));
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
            set
            {
                SetProperty(ref _currentEngSubPageViewModel, value);
                OnPropertyChanged(nameof(CurrentEngSubPageViewModel));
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
                    CurrentEngSubPageViewModel = LaserControlVM;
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

        private void LoadDXFFile()
        {
            ClearFiles(DxfTempFilePath, "dxf");
            AddtoChuckOffsetX = AddtoChuckOffsetY = 0;
            DXFVM.DrawThick = 0.33;
            DXFVM.LoadDxfFile();
            DxfFilePath = DXFVM.PathDXFFile;
            SelectedDXFControl = DXFVM;
            DXFSegmentsListItems = new ObservableCollection<DxfPathInfo>(DXFVM.AllParsedModels.SelectMany(m => m.Paths));
            foreach(var cell in DXFSegmentsListItems)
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
            tmpDXFVM.SaveDxfFile(tmpDXFVM.AllParsedModels.SelectMany(m => m.Paths).ToList(),$"{DxfTempFilePath}ProcessFile.dxf");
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

        #region Task Handlers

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

        public void HandleLightControlTaskCommandMessage(object recipient, LightControlTaskCommandMessage message)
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

        public void HandleRemoteControlTaskCommandMessage(object recipient, RemoteControlTaskCommandMessage message)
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
                    if (LaserControlVM.LaserAttenuator < 0 || LaserControlVM.LaserAttenuator > 100)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "LaserTaskCommand Fire", "Attenuator", $"Attenuator is not between [0 - 100]"));
                        return;
                    }
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Energy, "Level", "OFF", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.PGConfig, "532nm", "", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Attenuator, "532nm", "", LaserControlVM.LaserAttenuator, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Burst, "Mode", "Continuous", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Energy, "Level", "Maximum", 0, "HandleStatusAlertMessage Fire", RecipeManagePageVM.RP_Delay_Value));
                    break;
                case LaserTaskCommand.Run:
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Run, "Run", "", 0, "HandleStatusAlertMessage Run", RecipeManagePageVM.RP_Delay_Value));
                    break;
                case LaserTaskCommand.Stop:
                    _FlowControl.AddTask(new LaserTask(LaserControlVM.CurrentLaser, LaserTaskCommand.Stop, "Stop", "", 0, "HandleStatusAlertMessage Stop", RecipeManagePageVM.RP_Delay_Value));
                    break;
            }
        }

        private void HandleEnergyMaxTaskCommandMessage(object recipient, EnergyMaxTaskCommandMessage message)
        {
            switch (message.Instruction)
            {
                case EnergyMaxTaskCommand.CallbackForUpdateValue:
                    var isSuccess = message.Parameters.ContainsKey("IsSuccess") ? bool.Parse(message.Parameters["IsSuccess"]) : false;
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "EnergyMax", "CallbackForUpdateValue", isSuccess ? "OK" : "Fail"));
                    double tmpeVal = EnergyMaxControlVM.EnergyMaxValue;
                    for(int i = 0; i < 10; i++)
                    {
                        Thread.Sleep(100);
                        Debug.WriteLine($"EnergyMax:{CurrentAttenValue}, {tmpeVal}, {EnergyMaxControlVM.EnergyMaxValue}");
                        tmpeVal = Math.Max(tmpeVal, EnergyMaxControlVM.EnergyMaxValue);
                    }
                    PFCDataSeries.Add(new DataPoint(CurrentAttenValue, tmpeVal));
                    UpdateAllCharts(1);
                    break;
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
            bool isSuccess;
            ACS.SPiiPlusNET.Axis axis;
            ACS.SPiiPlusNET.Axis axis2;
            double position;
            double dependencyPosition;
            switch (message.Instruction)
            {
                case MotionTaskCommand.MoveTo_Position:
                    motion_XY_LaserOffset = MotionPositionsDatas.Select(x => x.Clone()).ToList().FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
                    isSuccess = message.Parameters.ContainsKey("IsSuccess") ? bool.Parse(message.Parameters["IsSuccess"]) : false;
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
                        DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (position - motion_XY_LaserOffset.Position_y);
                    }
                    break;
                case MotionTaskCommand.MoveTo_Position_Axes:
                    {
                        motion_XY_LaserOffset = MotionPositionsDatas.Select(x => x.Clone()).ToList().FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
                        isSuccess = message.Parameters.ContainsKey("IsSuccess") ? bool.Parse(message.Parameters["IsSuccess"]) : false;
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
                            //DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (MotionDashboardViewModel.StagePosYValue - motion_XY_LaserOffset.Position_y);
                            DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (dependencyPosition - motion_XY_LaserOffset.Position_y);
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
                            _IsMotorHomeAxisXBuffer = true;
                        if (programBuffer == ProgramBuffer.ACSC_BUFFER_1)
                            _IsMotorHomeAxisYBuffer = true;
                        break;
                    }
            }
        }

        private void HandleTaskFlowControlMessage(object recipient, TaskFlowControlMessage message)
        {
            MotionPositionsModel motion_XY_LaserOffset = MotionPositionsDatas.Select(x => x.Clone()).ToList().FirstOrDefault(x => x.Name == "XY_Pos_LaserOffset");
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
                    DXFVM.SpotLightPosX = MotionDashboardViewModel.StagePosXValue - motion_XY_LaserOffset.Position_x;
                    DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (MotionDashboardViewModel.StagePosYValue - motion_XY_LaserOffset.Position_y);
                    MotionDashboardViewModel.SetAxisDataAsDefault();
                    //_AcsControllerService.StopPeg(AxisX);
                    Debug.WriteLine($"Reset:SpotLigh({MotionDashboardViewModel.StagePosXValue}, {MotionDashboardViewModel.StagePosYValue})");
                    break;
                case FlowControlTaskCommand.Start:
                    {
                        _taskStartTime = DateTime.Now;
                        _taskElapsed = TimeSpan.Zero;
                        _taskTimer.Start();
                        OnPropertyChanged(nameof(TaskElapsedTimeString));
                        DXFVM.SpotLightPosX = MotionDashboardViewModel.StagePosXValue - motion_XY_LaserOffset.Position_x;
                        DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (MotionDashboardViewModel.StagePosYValue - motion_XY_LaserOffset.Position_y);
                        break;
                    }
                case FlowControlTaskCommand.Stop:
                    {
                        if (_taskStartTime.HasValue)
                        {
                            if (MotionDashboardViewModel.AcsControllerService.IsConnected)
                            {
                                MotionDashboardViewModel.AcsControllerService.HaltAllSystemAxes();
                            }
                            _taskElapsed = DateTime.Now - _taskStartTime.Value;
                            _taskTimer.Stop();
                            OnPropertyChanged(nameof(TaskElapsedTimeString)); 
                            DXFVM.SpotLightPosX = MotionDashboardViewModel.StagePosXValue - motion_XY_LaserOffset.Position_x;
                            DXFVM.SpotLightPosY = DXFVM.DxfBoundsTop - (MotionDashboardViewModel.StagePosYValue - motion_XY_LaserOffset.Position_y);
                            //_AcsControllerService.StopPeg(AxisX);
                            MotionDashboardViewModel.SetAxisDataAsDefault();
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
                    diosettingVM.Value = message.Status;
                    RecipeManagePageVM.VacumnStatus = message.Status;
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
                    // 對應 Author → UserMode（0=Admin, 1=Engineer, 2=Operator）
                    UserMode = (int)message._AuthEnum == 2
                        ? 2
                        : (int)message._AuthEnum == 1
                            ? 1
                            : 0;

                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS, "User Switch", message._Action,
                        $"切換至 {message._AuthEnum} | {message._Message}"));
                    break;

                case "LoginFailed":
                    UserMode = 2; // Operator
                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS, "User Switch", "LoginFailed",
                        $"登入失敗，強制 Operator | {message._Message}"));
                    break;

                case "Logout":
                    UserMode = 2; // Operator
                    _Messenger?.Send(new LogMessage(
                        LogSource.SYS, "User Switch", "Logout", "登出成功"));
                    break;

                case "Cancel":
                    // 不改變任何狀態
                    break;
            }
        }

        #endregion

        #region SPDA01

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

        #region Command Flow

        public void FlowControl_Insert_AutoRun()
        {
            _Messenger?.Send(new LogMessage(LogSource.UI, "自動流程", "Start", "進行自動流程"));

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
                    return;
                }
            }

            #region Set Parameters

            _FlowControlAbort = false;
            _FlowControlRunningAbort = false;
            if (RecipeManagerList.Count <= 0)
            {
                StatusAlertWindowVM.Left = ((int)Application.Current.MainWindow.Left) + ((int)Application.Current.MainWindow.Width) / 2;
                StatusAlertWindowVM.Top = ((int)Application.Current.MainWindow.Top) + ((int)Application.Current.MainWindow.Height) / 2;
                StatusAlertWindowVM.ButtonType = 0;
                StatusAlertWindowVM.AlertMessage = $"製程未選取，請選擇製程";
                var alertWindow = new StatusAlertWindow(_Messenger, StatusAlertWindowVM);
                alertWindow.Owner = Application.Current.MainWindow; ;
                alertWindow.ShowDialog();
                return;
            }

            var laserService = LaserControlVM.CurrentLaser;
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
                    foreach (var cell in RecipeManagerList)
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
            var ctx = new Recipes.RecipeRuntimeContext();
            ctx.Acs = _AcsControllerService;
            ctx.Laser = LaserControlVM.CurrentLaser;
            ctx.AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0;
            ctx.AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1;
            ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort;
            ctx.PathProvider = pathProvider;

            // Load XAML + Validate + Compile + Enqueue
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

            var laserService = LaserControlVM.CurrentLaser;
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
            var ctx = new Recipes.RecipeRuntimeContext();
            ctx.Acs = _AcsControllerService;
            ctx.Laser = LaserControlVM.CurrentLaser;
            ctx.BeamView = BeamViewControlVM.BeamViewAdapter;
            ctx.AxisX = ACS.SPiiPlusNET.Axis.ACSC_AXIS_0;
            ctx.AxisY = ACS.SPiiPlusNET.Axis.ACSC_AXIS_1;
            ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort;

            // Load XAML + Validate + Compile + Enqueue
            var recipeFactory = new Recipes.RecipeFactory();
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

        #endregion

            #region Math

        public static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        #endregion
    }
}
