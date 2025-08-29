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
using SimpleSuperBIN_472.Enum;
using System.Drawing.Printing;

namespace SimpleSuperBIN_472.ViewModel
{
    public class MainWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "MainWindowViewModel";

        public MainWindowViewModel()
        {
            DXFVM = new DxfCanvasUserControlModel();
            DXFVM.ControlWidth = 320;
            DXFVM.ControlHeight = 180;
            DXFVM.PropertyChanged += DXFVM_PropertyChanged;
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
        }

        private void DXFVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            OnPropertyChanged(e.PropertyName);
        }

        #region Fields

        private DxfCanvasUserControlModel _DXFVM;
        private int _SpotLightPosX = 0;
        private int _SpotLightPosY = 0;
        private string _TempText = string.Empty;
        private int _TabMainSelectedIndex = 0;
        private string _DxfFilePath = "";

        #endregion

        #region Properties

        public DxfCanvasUserControlModel DXFVM
        {
            get => _DXFVM;
            set
            {
                _DXFVM = value;
                OnPropertyChanged(nameof(DXFVM));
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
                case PageEnum.DXF:
                    TabMainSelectedIndex = 2;
                    break;
            }
        }

        private PageEnum _SelectedPage = PageEnum.Home;
        public PageEnum SelectedPage { get => _SelectedPage; set { _SelectedPage = value; OnPropertyChanged(nameof(SelectedPage)); } }

        private EngSubPageEnum _SelectedEngSubPage = EngSubPageEnum.MotionController;
        public EngSubPageEnum SelectedEngSubPage { get => _SelectedEngSubPage; set { _SelectedEngSubPage = value; OnPropertyChanged(nameof(SelectedEngSubPage)); } }

        private void LoadDXFFile()
        {
            DXFVM.DrawThick = 0.1;
            DXFVM.LoadDxfFile();
            DxfFilePath = DXFVM.PathDXFFile;
        }

        #endregion

        #region Commands

        public RelayCommand ZoomInCommand { get; }
        public RelayCommand ZoomOutCommand { get; }
        public RelayCommand LoadCommand { get; }
        public RelayCommand LoadDXFFileCommand { get; }
        public RelayCommand SaveCommand { get; }
        public RelayCommand ResetViewCommand { get; }
        public RelayCommand SpotLightCommand { get; }
        public RelayCommand IntersectionCommand { get; }
        public RelayCommand SetACSAxesCommand { get; }
        public RelayCommand GetACSPL_LCICommand { get; }
        public RelayCommand SelectPageTypeCommand { get; }

        public RelayCommand LaserCommand { get; }

        #endregion
    }
}
