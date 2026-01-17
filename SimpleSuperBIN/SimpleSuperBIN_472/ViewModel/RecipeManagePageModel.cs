using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_472.Model;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Win_DXFConverter_DLL.ViewModel;
using Win_LaserControl.ViewModel;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    public class RecipeManagePageModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "RecipeManagePageModel";
        private readonly IMessenger _Messenger;

        public RecipeManagePageModel(IMessenger messenger, ObservableCollection<LaserSettingModel> laserSettingModels)
        {
            _Messenger = messenger;
            LaserSettingDatas = laserSettingModels;
            if (LaserSettingsNames.Count > 0)
                SelectedLaserSettingName = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532")).Name;

            DXFVM = new DxfCanvasUserControlModel();
            DXFVM.ControlWidth = 320;
            DXFVM.ControlHeight = 180;
            DXFVM.AllowSelectedListSize = 1;
            DXFVM.DrawThick = 1;
            DXFVM.IsUseSupportLine = true;

            InitializeCommands();
        }

        private void InitializeCommands()
        {
            TabMainSelectedIndexCommand = new RelayCommand(_ =>
            {
                if (_ is string pageIndex)
                {
                    switch (pageIndex)
                    {
                        case "0":
                            TabMainSelectedIndex = 0;
                            break;
                        case "1":
                            TabMainSelectedIndex = 1;
                            break;
                        case "2":
                            TabMainSelectedIndex = 2;
                            break;
                        default:
                            break;
                    }
                }
            });

            SampleRecipeSnakeMotionCommand = new RelayCommand(_ =>
            {
                if (_ is string sampleRecipeIndex)
                {
                    ObservableCollection<Point> positionArray;
                    DXFVM.AllParsedModels.Clear();
                    DXFVM.SelectpathsToDraw.Clear();
                    DXFVM.SelectedPathList.Clear();
                    if (RP_Diameter_Value < 0)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeManagePageModel", "SampleRecipeSnakeMotionCommand", $"Diameter value should be positive."));
                    }
                    if (RP_PitchX_Value < 0)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeManagePageModel", "SampleRecipeSnakeMotionCommand", $"Diameter value should be positive."));
                    }
                    if (RP_PitchY_Value < 0)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeManagePageModel", "SampleRecipeSnakeMotionCommand", $"Diameter value should be positive."));
                    }
                    switch (sampleRecipeIndex)
                    {
                        case "SType":
                            TabSampleRecipeSelectedIndex = 0;
                            //RP_Diameter_Value = 200.0;
                            //RP_PitchX_Value = 10.0;
                            //RP_PitchY_Value = 10.0;
                            if (LaserSettingsNames.Count > 0)
                                SelectedLaserSettingName = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532")).Name;

                            positionArray = WaferPathGenerator.GenerateCenterSnakePath(RP_PitchX_Value, RP_PitchY_Value, RP_Diameter_Value);
                            DXFVM.AddDXFPath(positionArray.ToList());
                            break;
                        case "UType":
                            TabSampleRecipeSelectedIndex = 1;
                            //RP_Diameter_Value = 10.0;
                            //RP_PitchX_Value = 10.0;
                            //RP_PitchY_Value = 10.0;
                            if (LaserSettingsNames.Count > 0)
                                SelectedLaserSettingName = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532")).Name;

                            positionArray = new ObservableCollection<Point>();
                            positionArray.Add(new Point(0, 0));
                            positionArray.Add(new Point(0 + RP_PitchX_Value, 0));
                            positionArray.Add(new Point(0 + RP_PitchX_Value, 0 + RP_PitchY_Value));
                            positionArray.Add(new Point(0, 0 + RP_PitchY_Value));
                            DXFVM.AddDXFPath(positionArray.ToList());
                            break;
                        default:
                            break;
                    }
                    OnPropertyChanged(nameof(RP_PositionX_Value));
                    OnPropertyChanged(nameof(RP_PositionY_Value));
                    OnPropertyChanged(nameof(RP_Delay_Value));
                    DXFVM.UpdateDisplay(true, true);
                    DXFVM.ResetView();
                    OnPropertyChanged(nameof(DXFVM));
                }
            });

            UpdatePathCommand = new RelayCommand(_ =>
            {
                DXFVM.UpdateDisplay(false, true);
            });

            ApplyCommand = new RelayCommand(_ =>
            {
                int wvLength = -1;
                if (SelectedLaserSetting.Name.Contains("355"))
                {
                    wvLength = 0;
                }
                else if (SelectedLaserSetting.Name.Contains("532"))
                {
                    wvLength = 1;
                }
                else if (SelectedLaserSetting.Name.Contains("1064"))
                {
                    wvLength = 2;
                }
                if (wvLength < 0)
                {
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeManagePageModel", "Command", $"SelectedLaserSetting name should be 355, 532 or 1064"));
                    return;
                }
                double attnValue = SelectedLaserSetting.AttnValue;
                int burstLength = SelectedLaserSetting.LaserBurstCount;
                LCM.CurrentLaser.ApplyConfigAsync(wvLength, attnValue, burstLength);
            });
        }

        #region Fields

        private LaserControlModel _LCM;
        private DxfCanvasUserControlModel _DXFVM;

        private ObservableCollection<LaserSettingModel> _LaserSettingDatas;
        public ObservableCollection<LaserSettingModel> LaserSettingDatas
        { 
            get => _LaserSettingDatas; 
            set 
            {
                _LaserSettingDatas = value;
                OnPropertyChanged(nameof(LaserSettingDatas));
            }
        }

        private string _SelectedLaserSettingName;
        public string SelectedLaserSettingName
        {
            get => _SelectedLaserSettingName;
            set
            {
                if (_SelectedLaserSettingName != value)
                {
                    _SelectedLaserSettingName = value;
                    OnPropertyChanged(nameof(SelectedLaserSettingName));
                    SelectedLaserSetting = LaserSettingDatas.FirstOrDefault(x => x.Name == value);
                }
            }
        }

        private LaserSettingModel _selectedLaserSetting;
        public LaserSettingModel SelectedLaserSetting
        {
            get => _selectedLaserSetting;
            set
            {
                if (_selectedLaserSetting != value)
                {
                    _selectedLaserSetting = value;
                    OnPropertyChanged(nameof(SelectedLaserSetting));
                }
            }
        }

        private int _SelectedIndexLaserSettingsNames = 0;
        public int SelectedIndexLaserSettingsNames
        {
            get => _SelectedIndexLaserSettingsNames;
            set
            {
                if (_SelectedIndexLaserSettingsNames != value)
                {
                    _SelectedIndexLaserSettingsNames = value;
                    OnPropertyChanged(nameof(SelectedIndexLaserSettingsNames));
                }
            }
        }

        public List<string> LaserSettingsNames
        {
            get
            {
                return LaserSettingDatas.Select(ls => ls.Name).ToList();
            }
        }

        private int _TabMainSelectedIndex = 0;
        private int _TabSampleRecipeSelectedIndex = 0;

        private double _RP_Diameter_Value = 200.0;
        private double _RP_PitchX_Value = 10.0;
        private double _RP_PitchY_Value = 10.0;
        private double _RP_PositionX_Value = 0.0;
        private double _RP_PositionY_Value = 0.0;
        private int _RP_Delay_Value = 1000;

        private bool _IsUseLaser = false;
        private int _Laser_WavelengthSelectedIndex = 0;

        #endregion

        #region Properties

        public LaserControlModel LCM
        {
            get => _LCM;
            set
            {
                _LCM = value;
                OnPropertyChanged(nameof(LCM));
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

        public int TabMainSelectedIndex
        {
            get => _TabMainSelectedIndex;
            set
            {
                if (_TabMainSelectedIndex != value)
                {
                    _TabMainSelectedIndex = value;
                    OnPropertyChanged(nameof(TabMainSelectedIndex));
                }
            }
        }

        public int TabSampleRecipeSelectedIndex
        {
            get => _TabSampleRecipeSelectedIndex;
            set
            {
                if (_TabSampleRecipeSelectedIndex != value)
                {
                    _TabSampleRecipeSelectedIndex = value;
                    OnPropertyChanged(nameof(TabSampleRecipeSelectedIndex));
                    OnPropertyChanged(nameof(IsShowRPSettings));
                    OnPropertyChanged(nameof(RP_Diameter_Title));
                    OnPropertyChanged(nameof(RP_PitchX_Title));
                    OnPropertyChanged(nameof(RP_PitchY_Title));
                    OnPropertyChanged(nameof(RP_PositionX_Title));
                    OnPropertyChanged(nameof(RP_PositionY_Title));
                    OnPropertyChanged(nameof(RP_Delay_Title)); 
                }
            }
        }

        public bool IsShowRPSettings
        {
            get => TabSampleRecipeSelectedIndex >= 0;
        }

        public string RP_Diameter_Title
        {
            get
            {
                switch (_TabSampleRecipeSelectedIndex)
                {
                    case 0:
                        return "Wafer Diameter (mm)";
                    case 1:
                        return "Beam Diameter (mm)";
                    default:
                        return "Diameter (mm)";
                }
            }
        }

        public string RP_PitchX_Title
        {
            get
            {
                switch (_TabSampleRecipeSelectedIndex)
                {
                    case 0:
                        return "Stamp Stamp X (mm)";
                    case 1:
                        return "Pitch X (mm)";
                    default:
                        return "Pitch X (mm)";
                }
            }
        }

        public string RP_PitchY_Title
        {
            get
            {
                switch (_TabSampleRecipeSelectedIndex)
                {
                    case 0:
                        return "Stamp Stamp Y (mm)";
                    case 1:
                        return "Pitch Y (mm)";
                    default:
                        return "Position X (mm)";
                }
            }
        }

        public string RP_PositionX_Title
        {
            get
            {
                switch (_TabSampleRecipeSelectedIndex)
                {
                    default:
                        return "Position X (mm)";
                }
            }
        }

        public string RP_PositionY_Title
        {
            get
            {
                switch (_TabSampleRecipeSelectedIndex)
                {
                    default:
                        return "Position Y (mm)";
                }
            }
        }

        public string RP_Delay_Title
        {
            get
            {
                switch (_TabSampleRecipeSelectedIndex)
                {
                    default:
                        return "Delay (ms)";
                }
            }
        }

        public double RP_Diameter_Value
        {
            get => _RP_Diameter_Value;
            set
            {
                if (_RP_Diameter_Value != value)
                {
                    _RP_Diameter_Value = value;
                    OnPropertyChanged(nameof(RP_Diameter_Value));
                }
            }
        }

        public double RP_PitchX_Value
        {
            get => _RP_PitchX_Value;
            set
            {
                if (_RP_PitchX_Value != value)
                {
                    _RP_PitchX_Value = value;
                    OnPropertyChanged(nameof(RP_PitchX_Value));
                }
            }
        }

        public double RP_PitchY_Value
        {
            get => _RP_PitchY_Value;
            set
            {
                if (_RP_PitchY_Value != value)
                {
                    _RP_PitchY_Value = value;
                    OnPropertyChanged(nameof(RP_PitchY_Value));
                }
            }
        }

        public double RP_PositionX_Value
        {
            get => _RP_PositionX_Value;
            set
            {
                if (_RP_PositionX_Value != value)
                {
                    _RP_PositionX_Value = value;
                    OnPropertyChanged(nameof(RP_PositionX_Value));
                }
            }
        }

        public double RP_PositionY_Value
        {
            get => _RP_PositionY_Value;
            set
            {
                if (_RP_PositionY_Value != value)
                {
                    _RP_PositionY_Value = value;
                    OnPropertyChanged(nameof(RP_PositionY_Value));
                }
            }
        }

        public int RP_Delay_Value
        {
            get => _RP_Delay_Value;
            set
            {
                if (_RP_Delay_Value != value)
                {
                    _RP_Delay_Value = value;
                    OnPropertyChanged(nameof(RP_Delay_Value));
                }
            }
        }

        public bool IsUseLaser
        {
            get => _IsUseLaser;
            set
            {
                if (_IsUseLaser != value)
                {
                    _IsUseLaser = value;
                    OnPropertyChanged(nameof(IsUseLaser));
                }
            }
        }

        public int Laser_WavelengthSelectedIndex
        {
            get => _Laser_WavelengthSelectedIndex;
            set
            {
                if (_Laser_WavelengthSelectedIndex != value)
                {
                    _Laser_WavelengthSelectedIndex = value;
                    OnPropertyChanged(nameof(Laser_WavelengthSelectedIndex));
                }
            }
        }

        #endregion

        #region Commands

        public RelayCommand TabMainSelectedIndexCommand { get; private set; }
        public RelayCommand SampleRecipeSnakeMotionCommand { get; private set; }
        public RelayCommand UpdatePathCommand { get; private set; }
        public RelayCommand ApplyCommand { get; private set; }

        #endregion
    }
}
