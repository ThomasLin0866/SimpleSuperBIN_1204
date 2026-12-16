using CommunityToolkit.Mvvm.Messaging;
using IxMilia.Dxf.Entities;
using Microsoft.Win32;
using Newtonsoft.Json;
using OxyPlot;
using SimpleSuperbIN_472.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Win_ACSController_472.Model;
using Win_DXFConverter_DLL.ViewModel;
using Win_IOController_DLL.Event;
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
            PFCDataSeries = new ObservableCollection<DataPoint>();
            if (LaserSettingsNames.Count > 0)
            {
                SelectedLaserSetting = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532"));
                // 設定名稱會觸發 LoadPFCForCurrentLaser() 載入對應 PFC
                SelectedLaserSettingName = SelectedLaserSetting.Name; 
            }

            DXFVM = new DxfCanvasUserControlModel();
            DXFVM.ControlWidth = 320;
            DXFVM.ControlHeight = 180;
            DXFVM.CurrentMouseMode = MouseModeEnum.Zoom;
            DXFVM.AllowSelectedListSize = 1;
            DXFVM.DrawThick = 0.5;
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
                        return;
                    }
                    if (RP_PitchX_Value < 0)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeManagePageModel", "SampleRecipeSnakeMotionCommand", $"PitchX value should be positive."));
                        return;
                    }
                    if (RP_PitchY_Value < 0)
                    {
                        _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeManagePageModel", "SampleRecipeSnakeMotionCommand", $"PitchY value should be positive."));
                        return;
                    }
                    List<SnakeRowResult> rows = new List<SnakeRowResult>();
                    List<double> attenuators = new List<double>();
                    double tmpAttenuator = 0;
                    if (LaserSettingsNames.Count > 0)
                        SelectedLaserSettingName = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532")).Name;
                    switch (sampleRecipeIndex)
                    {
                        case "SType":
                            TabSampleRecipeSelectedIndex = 0;
                            TabSampleRecipeChecked_SType = true;

                            tmpAttenuator = Math.Round(TransferLaserEnergyToAttenuator(SelectedLaserSetting.LaserEnergy), 2);
                            SelectedLaserSetting.AttnValue = tmpAttenuator;

                            // 1) 依 wafer/pitch 計算：每 row 一條 polyline + per-point Attenuators
                            rows = WaferPathGenerator.GenerateCenterSnakeRowsWithAttenuators(
                                RP_PitchX_Value, RP_PitchY_Value, RP_Diameter_Value,
                                defaultAttenuator: tmpAttenuator,
                                defaultEnergy: SelectedLaserSetting.LaserEnergy,
                                defaultBurstCount: SelectedLaserSetting.LaserBurstCount);

                            // 2) 用 ProcessingUnitBuilder 把每 row 變成一個加工單位（RecipeManager）
                            //    每個 RecipeManager 內：RecipeDxfPathInfos = 1 條 polyline、Attenuators = per-point（與 vertices 對齊）
                            GeneratedRecipeManagers = ProcessingUnitBuilder.BuildRowUnitsAsRecipeManagers(
                                rows,
                                SelectedLaserSetting,
                                recipeName: "SnakeRowUnits",        // 可以換成 UI 的 RecipeName
                                laserControlType: LaserControlType.FixedBeam);

                            // 3) DXFVM Preview：顯示多條 PolyLine（每 row 一條）
                            //    保留並加上逐 row Add
                            foreach (var row in rows)
                            {
                                if (row?.Points != null && row.Points.Count >= 2)
                                    DXFVM.AddDXFPath(row.Points, DxfEntityType.LwPolyline);
                            }

                            // 4) 若需要「總 Attenuators」debug，可把各 row 串起來
                            //    已改成「每 row 一個 RecipeManager」，通常不再需要 LastSnakeAttenuators。
                            LastSnakeAttenuators = rows.SelectMany(r => r.Attenuators).ToList();
                            LaserSnakeEnerties = rows.SelectMany(r => r.Energies).ToList();
                            break;
                        case "UType":
                            TabSampleRecipeSelectedIndex = 1;
                            TabSampleRecipeChecked_UType = true;

                            // 目標：2 條水平線（下邊與上邊），各自一個加工單位
                            // 座標：以 (0,0) 為左下角，寬 = PitchX，高 = PitchY
                            double x0 = 0.0;
                            double x1 = RP_PitchX_Value;
                            double y0 = 0.0;
                            double y1 = RP_PitchY_Value;

                            // 1) 建兩條水平線 points（注意第二條反向）
                            var row0Pts = new List<Point> { new Point(x0, y0), new Point(x1, y0) }; // 下行 L->R
                            var row1Pts = new List<Point> { new Point(x1, y1), new Point(x0, y1) }; // 上行 R->L

                            // 2) 轉成 row results（per-point Attenuators 先預設同值）
                            tmpAttenuator = Math.Round(TransferLaserEnergyToAttenuator(SelectedLaserSetting.LaserEnergy), 2);
                            SelectedLaserSetting.AttnValue = tmpAttenuator;
                            rows = new List<SnakeRowResult>
                            {
                                new SnakeRowResult
                                {
                                    RowIndex = 0,
                                    RowY = y0,
                                    Points = row0Pts,
                                    Attenuators = Enumerable.Repeat(tmpAttenuator, row0Pts.Count).ToList(),
                                    Energies = Enumerable.Repeat(SelectedLaserSetting.LaserEnergy, row0Pts.Count).ToList(),
                                    BurstCounts = Enumerable.Repeat(SelectedLaserSetting.LaserBurstCount, row0Pts.Count).ToList(),
                                    PitchX = RP_PitchX_Value,
                                    PitchY = RP_PitchY_Value,
                                    WaferDiameter = RP_Diameter_Value
                                },
                                new SnakeRowResult
                                {
                                    RowIndex = 1,
                                    RowY = y1,
                                    Points = row1Pts,
                                    Attenuators = Enumerable.Repeat(tmpAttenuator, row1Pts.Count).ToList(),
                                    Energies = Enumerable.Repeat(SelectedLaserSetting.LaserEnergy, row1Pts.Count).ToList(),
                                    BurstCounts = Enumerable.Repeat(SelectedLaserSetting.LaserBurstCount, row1Pts.Count).ToList(),
                                    PitchX = RP_PitchX_Value,
                                    PitchY = RP_PitchY_Value,
                                    WaferDiameter = RP_Diameter_Value
                                }
                            };

                            // 3) 生成加工單位（2 個 RecipeManager），供 MainWindowVM 接手到 RecipeManagerList
                            GeneratedRecipeManagers = ProcessingUnitBuilder.BuildRowUnitsAsRecipeManagers(
                                rows,
                                SelectedLaserSetting,
                                recipeName: "UTypeRowUnits",
                                laserControlType: LaserControlType.FixedBeam);

                            // 4) DXFVM Preview：顯示 2 條 polyline
                            DXFVM.AddDXFPath(row0Pts, DxfEntityType.LwPolyline); // 第一條水平線
                            DXFVM.AddDXFPath(row1Pts, DxfEntityType.LwPolyline); // 第二條水平線

                            // 可選：如果還要維持舊的 LastSnakeAttenuators debug 值（非必要）
                            LastSnakeAttenuators = rows.SelectMany(r => r.Attenuators).ToList();
                            break;
                        case "SType_Backup":
                            TabSampleRecipeSelectedIndex = 0;
                            if (LaserSettingsNames.Count > 0)
                                SelectedLaserSettingName = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532")).Name;

                            var result = WaferPathGenerator.GenerateCenterSnakePathWithAttenuators(
                                RP_PitchX_Value, RP_PitchY_Value, RP_Diameter_Value,
                                defaultAttenuator: SelectedLaserSetting.AttnValue);

                            LastSnakeAttenuators = result.Attenuators.ToList();
                            DXFVM.AddDXFPath(result.Points.ToList(), DxfEntityType.LwPolyline);
                            break;
                        case "UType_Backup":
                            TabSampleRecipeSelectedIndex = 1;
                            if (LaserSettingsNames.Count > 0)
                                SelectedLaserSettingName = LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532")).Name;

                            positionArray = new ObservableCollection<Point>();
                            positionArray.Add(new Point(0, 0));
                            positionArray.Add(new Point(0 + RP_PitchX_Value, 0));
                            positionArray.Add(new Point(0 + RP_PitchX_Value, 0 + RP_PitchY_Value));
                            positionArray.Add(new Point(0, 0 + RP_PitchY_Value));
                            DXFVM.AddDXFPath(positionArray.ToList(), DxfEntityType.LwPolyline);
                            break;
                        default:
                            break;
                    }
                    SnakeRows = new ObservableCollection<SnakeRowResult>(rows);
                    InjectEnergyToAttenuatorFunc();
                    OnPropertyChanged(nameof(RP_PositionX_Value));
                    OnPropertyChanged(nameof(RP_PositionY_Value));
                    OnPropertyChanged(nameof(RP_Delay_Value));
                    DXFVM.UpdateDisplay(true, true);
                    DXFVM.ResetView();
                    OnPropertyChanged(nameof(DXFVM));
                    RecipeParameterChanged = true;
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
                //LCM.CurrentLaser.ApplyConfigAsync(wvLength, attnValue, burstLength);
            });

            RecipeToolsCommand = new RelayCommand(_ =>
            {
                if (_ is string flag)
                {
                    switch (flag)
                    {
                        case "Apply":
                            ApplyRecipe();
                            break;
                        case "Save":
                            SaveRecipe();
                            break;
                        case "SaveAs":
                            SaveRecipeAs();
                            break;
                        case "Load":
                            LoadRecipe();
                            break;
                        default:
                            break;
                    }
                }
            });

            RecipePageVacumnCommand = new RelayCommand(_ =>
            {
                if (_ is string flag)
                {
                    _Messenger?.Send(new IOControlEventData() { Port = 2, Bit = 0, Status = flag == "ON", Direction = Win_IOController_DLL.Enum.IOControlDirection.Output });
                }
            });

            RecipePageStageCommand = new RelayCommand(_ =>
            {
                if (_ is string flag)
                {
                    if (MessageBox.Show("是否移動 Stage 到 Unload 位置 ?", "警告", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                    {
                        _Messenger?.Send(new AxisEventData() { _msg = flag });
                    }
                }
            });

        }

        private void InjectEnergyToAttenuatorFunc()
        {
            foreach (var row in SnakeRows)
            {
                row.EnergyToAttenuatorFunc = TransferLaserEnergyToAttenuator;
                row.IsPFCEmptyFunc = () => !IsPFCDataAvailable;
            }
        }

        private double TransferLaserEnergyToAttenuator(double energy)
        {
            if (energy <= 0) return 0.0;
            // PFC 未載入（空）時無法換算，回傳 0（避免 points[0] 例外），UI 的 Attenuator 欄會以紅色顯示
            if (PFCDataSeries == null || PFCDataSeries.Count == 0)
                return 0.0;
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

        public void LoadPFCFile(string PathDFCFile)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PathDFCFile) || !System.IO.File.Exists(PathDFCFile))
                {
                    IsPFCDataAvailable = false;
                    _Messenger?.Send(new LogMessage(LogSource.SYS, "PFC檔案不存在", PathDFCFile, "Energy→Attenuator 換算將回傳 0"));
                    return;
                }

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
                PFCDataSeries = points;
                IsPFCDataAvailable = points.Count > 0;
            }
            catch (Exception ex)
            {
                IsPFCDataAvailable = false;
                _Messenger?.Send(new LogMessage(LogSource.SYS, "PFC檔案載入失敗", PathDFCFile, ex.Message));
            }
        }

        private void LoadPFCForCurrentLaser()
        {
            if (SelectedLaserSetting == null) return;
            if (!string.IsNullOrWhiteSpace(SelectedLaserSetting.PfcFile))
                LoadPFCFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports", SelectedLaserSetting.PfcFile));
            else
                // DB 未設定 PfcFile 時，依波長自動從 supports\ 挑選對應 .pfc（與主視窗行為一致）
                LoadPFCFile(AutoResolvePFCFile(SelectedLaserSetting));
        }

        /// <summary>
        /// 依雷射波長從 supports\ 自動挑選對應的 .pfc（例如 532nm → SPDA01_532nm.pfc）。
        /// 找不到時回傳 null，由 LoadPFCFile 記錄並保持 IsPFCDataAvailable=false。
        /// </summary>
        private string AutoResolvePFCFile(LaserSettingModel laserSetting)
        {
            if (laserSetting == null) return null;

            string supportDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supports");
            if (!Directory.Exists(supportDir)) return null;

            string wavelength = ExtractWavelength(laserSetting);
            if (string.IsNullOrWhiteSpace(wavelength)) return null;

            // 優先取標準檔名 SPDA01_<wavelength>nm.pfc
            string canonical = Path.Combine(supportDir, $"SPDA01_{wavelength}nm.pfc");
            if (File.Exists(canonical)) return canonical;

            // 退而求其次：檔名含該波長數字的第一個 .pfc
            return Directory.GetFiles(supportDir, "*.pfc")
                .FirstOrDefault(f => Path.GetFileName(f).Contains(wavelength));
        }

        private string ExtractWavelength(LaserSettingModel laserSetting)
        {
            if (laserSetting == null) return string.Empty;

            // 優先使用 WaveLength（"532nm"），否則從 Name（"Laser_532nm"）解析
            var source = !string.IsNullOrWhiteSpace(laserSetting.WaveLength)
                ? laserSetting.WaveLength
                : laserSetting.Name;

            if (string.IsNullOrWhiteSpace(source)) return string.Empty;

            // 取出連續數字（532nm → 532）
            var match = System.Text.RegularExpressions.Regex.Match(source, @"\d+");
            return match.Success ? match.Value : string.Empty;
        }

        private void ApplyRecipe()
        {
            GeneratedRecipeManagers = ProcessingUnitBuilder.BuildRowUnitsAsRecipeManagers(
                SnakeRows.ToList(),
                SelectedLaserSetting,
                recipeName: "SnakeRowUnits",
                laserControlType: LaserControlType.FixedBeam
            );
            RecipeParameterChanged = false;
        }

        private void SaveRecipe(string path)
        {
            var json = JsonConvert.SerializeObject(SnakeRows, Formatting.Indented);
            File.WriteAllText(path, json, Encoding.UTF8);
            LastRecipePath = path;
            Model.RecipeTrace.Write("SAVE_PARA", $"File={path}; {DescribeParameters()}");
        }

        private string DescribeParameters()
        {
            return $"Rows={SnakeRows?.Count ?? 0}, Disabled={SnakeRows?.Count(r => !r.IsEnabled) ?? 0}, PitchX={RP_PitchX_Value}, PitchY={RP_PitchY_Value}, Diameter={RP_Diameter_Value}";
        }

        private void SaveRecipeAs()
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Recipe Files (*.para)|*.para",
                DefaultExt = ".para"
            };
            if (dlg.ShowDialog() == true)
            {
                SaveRecipe(dlg.FileName);
            }
        }

        private void SaveRecipe()
        {
            if (!string.IsNullOrEmpty(_LastRecipePath))
            {
                SaveRecipe(_LastRecipePath);
            }
            else
            {
                SaveRecipeAs();
            }
        }

        private void LoadRecipe()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Recipe Files (*.para)|*.para",
                DefaultExt = ".para"
            };
            if (dlg.ShowDialog() == true)
            {
                LoadRecipeFromPath(dlg.FileName);
            }
        }

        /// <summary>依指定路徑載入並套用 Recipe（供檔案對話框與 RecipeTrace 雙擊重載共用）。</summary>
        public void LoadRecipeFromPath(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeTrace", "LoadRecipe", $"檔案不存在：{path}"));
                return;
            }

            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                var loaded = JsonConvert.DeserializeObject<ObservableCollection<SnakeRowResult>>(json);
                if (loaded != null)
                {
                    SnakeRows = loaded;
                    LastRecipePath = path;
                    Model.RecipeTrace.Write("LOAD_PARA", $"File={path}; Rows={SnakeRows.Count}; Disabled={SnakeRows.Count(r => !r.IsEnabled)}");
                    InjectEnergyToAttenuatorFunc();
                    if (SnakeRows.Count == 2)
                    {
                        if (SnakeRows[0].Points.Count == 2 && SnakeRows[1].Points.Count == 2)
                        {
                            TabSampleRecipeSelectedIndex = 1; // U-Type
                            TabSampleRecipeChecked_SType = false;
                            TabSampleRecipeChecked_UType = true;
                        }
                    }
                    else if (SnakeRows.Count > 0)
                    {
                        TabSampleRecipeSelectedIndex = 0; // S-Type
                        TabSampleRecipeChecked_SType = true;
                        TabSampleRecipeChecked_UType = false;
                    }
                    if (SnakeRows.Count > 0)
                    {
                        RP_PitchX_Value = SnakeRows[0].PitchX;
                        RP_PitchY_Value = SnakeRows[0].PitchY;
                        RP_Diameter_Value = SnakeRows[0].WaferDiameter;
                    }
                }
                ApplyRecipe();

                DXFVM.AllParsedModels.Clear();
                DXFVM.SelectpathsToDraw.Clear();
                DXFVM.SelectedPathList.Clear();
                foreach (var row in SnakeRows)
                {
                    if (row?.Points != null && row.Points.Count >= 2)
                        DXFVM.AddDXFPath(row.Points, DxfEntityType.LwPolyline);
                }
                DXFVM.UpdateDisplay(true, true);
                DXFVM.ResetView();
                OnPropertyChanged(nameof(DXFVM));
                RecipeParameterChanged = true;
            }
            catch (Exception ex)
            {
                _Messenger?.Send(new LogMessage(LogSource.SYS, "RecipeTrace", "LoadRecipe", $"載入失敗：{ex.Message}"));
            }
        }

        #region Fields

        private LaserControlModel _LCM;
        private DxfCanvasUserControlModel _DXFVM;

        private ObservableCollection<DataPoint> _PFCDataSeries;
        private bool _IsPFCDataAvailable = false;

        private ObservableCollection<LaserSettingModel> _LaserSettingDatas;

        private string _SelectedLaserSettingName;

        private LaserSettingModel _SelectedLaserSetting;

        private int _SelectedIndexLaserSettingsNames = 0;

        private int _TabMainSelectedIndex = 0;
        private int _TabSampleRecipeSelectedIndex = 0;

        private double _RP_Diameter_Value = 200.0;
        private double _RP_PitchX_Value = 10.0;
        private double _RP_PitchY_Value = 10.0;
        private double _RP_PositionX_Value = 0.0;
        private double _RP_PositionY_Value = 0.0;
        private int _RP_Delay_Value = 1000;

        private bool _IsUseLaser = true;
        private int _Laser_WavelengthSelectedIndex = 0;

        private ObservableCollection<RecipeManager> _GeneratedRecipeManagers = new ObservableCollection<RecipeManager>();
        private ObservableCollection<SnakeRowResult> _SnakeRows = new ObservableCollection<SnakeRowResult>();
        private SnakeRowResult _SelectedSnakeRowsItem = null;

        private string _LastRecipePath = string.Empty;
        private bool _VacumnStatus = false;
        private bool _RecipeParameterChanged = false;

        #endregion

        #region Properties

        public bool RecipeParameterChanged
        {
            get => _RecipeParameterChanged;
            set
            {
                SetProperty(ref _RecipeParameterChanged, value);
                OnPropertyChanged(nameof(RecipeParameterChanged));
            }
        }

        public bool VacumnStatus
        {
            get => _VacumnStatus;
            set
            {
                SetProperty(ref _VacumnStatus, value);
                OnPropertyChanged(nameof(VacumnStatus));
                OnPropertyChanged(nameof(VacumnStatusText));
            }
        }

        public string VacumnStatusText
        {
            get => VacumnStatus ? "Vacumn ON" : "Vacumn OFF";
        }

        public string LastRecipePath
        {
            get => _LastRecipePath;
            set
            {
                SetProperty(ref _LastRecipePath, value);
                OnPropertyChanged(nameof(LastRecipePath));
            }
        }

        public ObservableCollection<DataPoint> PFCDataSeries
        {
            get => _PFCDataSeries;
            set
            {
                _PFCDataSeries = value;
                OnPropertyChanged(nameof(PFCDataSeries));
            }
        }

        public bool IsPFCDataAvailable
        {
            get => _IsPFCDataAvailable;
            set { SetProperty(ref _IsPFCDataAvailable, value); }
        }

        public ObservableCollection<LaserSettingModel> LaserSettingDatas
        {
            get => _LaserSettingDatas;
            set
            {
                _LaserSettingDatas = value;
                OnPropertyChanged(nameof(LaserSettingDatas));
            }
        }

        public string SelectedLaserSettingName
        {
            get => _SelectedLaserSettingName;
            set
            {
                if (_SelectedLaserSettingName != value)
                {
                    SetProperty(ref _SelectedLaserSettingName, value);
                    OnPropertyChanged(nameof(SelectedLaserSettingName));
                    SelectedLaserSetting = LaserSettingDatas.FirstOrDefault(x => x.Name == value);
                    LoadPFCForCurrentLaser();
                    RecipeParameterChanged = true;
                }
            }
        }

        public LaserSettingModel SelectedLaserSetting
        {
            get => _SelectedLaserSetting;
            set
            {
                if (_SelectedLaserSetting != value)
                {
                    SetProperty(ref _SelectedLaserSetting, value);
                    OnPropertyChanged(nameof(SelectedLaserSetting));
                    RecipeParameterChanged = true;
                }
            }
        }

        public int SelectedIndexLaserSettingsNames
        {
            get => _SelectedIndexLaserSettingsNames;
            set
            {
                if (_SelectedIndexLaserSettingsNames != value)
                {
                    SetProperty(ref _SelectedIndexLaserSettingsNames, value);
                    OnPropertyChanged(nameof(SelectedIndexLaserSettingsNames));
                    RecipeParameterChanged = true;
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

        public ObservableCollection<RecipeManager> GeneratedRecipeManagers
        {
            get => _GeneratedRecipeManagers;
            set
            {
                _GeneratedRecipeManagers = value;
                OnPropertyChanged(nameof(GeneratedRecipeManagers));

            }
        }

        public ObservableCollection<SnakeRowResult> SnakeRows
        {
            get => _SnakeRows;
            set
            {
                if (_SnakeRows != null)
                {
                    foreach (var oldRow in _SnakeRows)
                        oldRow.PropertyChanged -= SnakeRow_PropertyChanged;
                }
                _SnakeRows = value;
                if (_SnakeRows != null)
                {
                    foreach (var newRow in _SnakeRows)
                        newRow.PropertyChanged += SnakeRow_PropertyChanged;
                }
                OnPropertyChanged(nameof(SnakeRows));
            }
        }

        // 啟用/停用加工行後需重新 APPLY 才會傳遞給 AUTO RUN
        private void SnakeRow_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SnakeRowResult.IsEnabled))
                RecipeParameterChanged = true;
        }

        public SnakeRowResult SelectedSnakeRowsItem
        {
            get => _SelectedSnakeRowsItem;
            set
            {
                try
                {
                    SetProperty(ref _SelectedSnakeRowsItem, value);
                    OnPropertyChanged(nameof(SelectedSnakeRowsItem));
                    DXFVM.UpdateDisplay(false, true);
                    DXFVM.ResetView();
                    if (null != _SelectedSnakeRowsItem)
                    {
                        DXFVM.HighLightObject(_SelectedSnakeRowsItem.RowIndex, Brushes.Yellow);
                    }
                    RecipeParameterChanged = true;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"SelectedSnakeRowsItem Exception:{ex.Message}");
                }
            }
        }

        public List<double> LastSnakeAttenuators { get; private set; } = new List<double>();
        public List<double> LaserSnakeEnerties { get; private set; } = new List<double>();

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
                    SetProperty(ref _TabMainSelectedIndex, value);
                    OnPropertyChanged(nameof(TabMainSelectedIndex));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _TabSampleRecipeSelectedIndex, value);
                    OnPropertyChanged(nameof(TabSampleRecipeSelectedIndex));
                    OnPropertyChanged(nameof(IsShowRPSettings));
                    OnPropertyChanged(nameof(RP_Diameter_Title));
                    OnPropertyChanged(nameof(RP_PitchX_Title));
                    OnPropertyChanged(nameof(RP_PitchY_Title));
                    OnPropertyChanged(nameof(RP_PositionX_Title));
                    OnPropertyChanged(nameof(RP_PositionY_Title));
                    OnPropertyChanged(nameof(RP_Delay_Title));
                    RecipeParameterChanged = true;
                }
            }
        }

        private bool _TabSampleRecipeChecked_SType = false;
        public bool TabSampleRecipeChecked_SType
        {
            get => _TabSampleRecipeChecked_SType;
            set { SetProperty(ref _TabSampleRecipeChecked_SType, value); OnPropertyChanged(nameof(TabSampleRecipeChecked_SType)); }
        }

        private bool _TabSampleRecipeChecked_UType = false;
        public bool TabSampleRecipeChecked_UType
        {
            get => _TabSampleRecipeChecked_UType;
            set { SetProperty(ref _TabSampleRecipeChecked_UType, value); OnPropertyChanged(nameof(TabSampleRecipeChecked_UType)); }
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
                    SetProperty(ref _RP_Diameter_Value, value);
                    OnPropertyChanged(nameof(RP_Diameter_Value));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _RP_PitchX_Value, value);
                    OnPropertyChanged(nameof(RP_PitchX_Value));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _RP_PitchY_Value, value);
                    OnPropertyChanged(nameof(RP_PitchY_Value));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _RP_PositionX_Value, value);
                    OnPropertyChanged(nameof(RP_PositionX_Value));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _RP_PositionY_Value, value);
                    OnPropertyChanged(nameof(RP_PositionY_Value));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _RP_Delay_Value, value);
                    OnPropertyChanged(nameof(RP_Delay_Value));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _IsUseLaser, value);
                    OnPropertyChanged(nameof(IsUseLaser));
                    RecipeParameterChanged = true;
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
                    SetProperty(ref _Laser_WavelengthSelectedIndex, value);
                    OnPropertyChanged(nameof(Laser_WavelengthSelectedIndex));
                    RecipeParameterChanged = true;
                }
            }
        }

        #endregion

        #region Fields & Properties

        private string _laserState = "-";
        public string LaserState
        {
            get => _laserState;
            set { _laserState = value; OnPropertyChanged(nameof(LaserState)); }
        }

        private string _laserTempTK6SH21 = "-";
        public string LaserTempTK6SH21
        {
            get => _laserTempTK6SH21;
            set { _laserTempTK6SH21 = value; OnPropertyChanged(nameof(LaserTempTK6SH21)); }
        }

        private string _laserTempTK6SH31 = "-";
        public string LaserTempTK6SH31
        {
            get => _laserTempTK6SH31;
            set { _laserTempTK6SH31 = value; OnPropertyChanged(nameof(LaserTempTK6SH31)); }
        }

        private string _laserTempTK6SH32 = "-";
        public string LaserTempTK6SH32
        {
            get => _laserTempTK6SH32;
            set { _laserTempTK6SH32 = value; OnPropertyChanged(nameof(LaserTempTK6SH32)); }
        }

        private string _laserEnergyLevel = "-";
        public string LaserEnergyLevel
        {
            get => _laserEnergyLevel;
            set { _laserEnergyLevel = value; OnPropertyChanged(nameof(LaserEnergyLevel)); }
        }

        private string _laserInterlockStatus = "-";
        public string LaserInterlockStatus
        {
            get => _laserInterlockStatus;
            set { _laserInterlockStatus = value; OnPropertyChanged(nameof(LaserInterlockStatus)); }
        }

        #endregion

        #region Commands

        public RelayCommand TabMainSelectedIndexCommand { get; private set; }
        public RelayCommand SampleRecipeSnakeMotionCommand { get; private set; }
        public RelayCommand UpdatePathCommand { get; private set; }
        public RelayCommand ApplyCommand { get; private set; }
        public RelayCommand RecipeToolsCommand { get; private set; }
        public RelayCommand RecipePageVacumnCommand { get; private set; }
        public RelayCommand RecipePageStageCommand { get; private set; }

        #endregion
    }
}
