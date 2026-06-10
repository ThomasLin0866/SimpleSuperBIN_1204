using System;
using System.Collections.ObjectModel;
using System.IO;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472.Configuration
{
    public class IniAppConfiguration : IAppConfiguration
    {
        private readonly CIniFile _visionFile;
        private readonly CIniFile _pressureMeterFile;
        private readonly CIniFile _dxfFile;
        private readonly CIniFile _laserControlFile;
        private readonly CIniFile _beamViewFile;
        private readonly CIniFile _ioCardFile;
        private readonly CIniFile _energyMaxFile;
        private static readonly string FilesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files");

        public IniAppConfiguration()
        {
            _visionFile = new CIniFile(Path.Combine(FilesDir, "Vision.ini"));
            _pressureMeterFile = new CIniFile(Path.Combine(FilesDir, "PressureMeter.ini"));
            _dxfFile = new CIniFile(Path.Combine(FilesDir, "DXF.ini"));
            _laserControlFile = new CIniFile(Path.Combine(FilesDir, "LaserControl.ini"));
            _beamViewFile = new CIniFile(Path.Combine(FilesDir, "BeamView.ini"));
            _ioCardFile = new CIniFile(Path.Combine(FilesDir, "IOCard.ini"));
            _energyMaxFile = new CIniFile(Path.Combine(FilesDir, "EnergyMax.ini"));

            _DIBoardName = new ObservableCollection<string>();
            _DIBoardIndex = new ObservableCollection<int>();
            _DOBoardName = new ObservableCollection<string>();
            _DOBoardIndex = new ObservableCollection<int>();
            _AIBoardName = new ObservableCollection<string>();
            _AIBoardIndex = new ObservableCollection<int>();
            _AOBoardName = new ObservableCollection<string>();
            _AOBoardIndex = new ObservableCollection<int>();
            for (int i = 0; i < DIPortCountMax; i++)
            {
                string s = $"DIPORT{i}";
                _DIBoardName.Add(_ioCardFile.GetKeyValue(s, "BoardName", ""));
                _DIBoardIndex.Add(_ioCardFile.GetKeyValue(s, "BoardIndex", 0));
            }
            for (int i = 0; i < DOPortCountMax; i++)
            {
                string s = $"DOPORT{i}";
                _DOBoardName.Add(_ioCardFile.GetKeyValue(s, "BoardName", ""));
                _DOBoardIndex.Add(_ioCardFile.GetKeyValue(s, "BoardIndex", 0));
            }
            for (int i = 0; i < AIPortCountMax; i++)
            {
                string s = $"AIPORT{i}";
                _AIBoardName.Add(_ioCardFile.GetKeyValue(s, "BoardName", ""));
                _AIBoardIndex.Add(_ioCardFile.GetKeyValue(s, "BoardIndex", 0));
            }
            for (int i = 0; i < AOPortCountMax; i++)
            {
                string s = $"AOPORT{i}";
                _AOBoardName.Add(_ioCardFile.GetKeyValue(s, "BoardName", ""));
                _AOBoardIndex.Add(_ioCardFile.GetKeyValue(s, "BoardIndex", 0));
            }
        }

        #region Database Settings
        
        public string DatabasePath =>
            Path.Combine(FilesDir, "superbcon.dat");

        #endregion

        #region EnergyMax

        public bool UseEnergyMax =>
            _energyMaxFile.GetKeyValue("EnergyMax", "IsUse", "0") == "1";

        public CIniFile EnergyMaxFile => _energyMaxFile;

        #endregion

        #region BeamView

        public CIniFile BeamViewFile => _beamViewFile;

        public bool UseBeamView =>
            _beamViewFile.GetKeyValue("BeamView", "IsUse", "0") == "1";

        public string BeamViewIpAddress =>
            _beamViewFile.GetKeyValue("BeamView", "IPAddress", "127.0.0.1");

        public int BeamViewPort =>
            int.Parse(_beamViewFile.GetKeyValue("BeamView", "Port", "5000"));

        #endregion

        #region Vision / Camera

        public string VisionCameraType =>
            _visionFile.GetKeyValue("CAMERA01", "Type", "OPT");

        #endregion

        #region EagleView

        public bool UseEagleView =>
            _visionFile.GetKeyValue("EagleView", "Type", "0") == "1";

        #endregion
        
        #region LightControl

        public string LightControlIpAddress =>
            _visionFile.GetKeyValue("LightControl", "IPAddress", "192.168.1.20");

        public int LightControlChannelCount =>
            int.Parse(_visionFile.GetKeyValue("LightControl", "ChannelCount", "4"));

        public int GetLightControlChannelDefault(int channelIndex) =>
            int.Parse(_visionFile.GetKeyValue("LightControl", $"Channel{channelIndex}", "0"));

        #endregion
        
        #region PressureMeter / Serial

        public bool PressureMeterNeedReconnect =>
            _pressureMeterFile.GetKeyValue("PressureMeter", "reconnect", "1") == "1";

        public string PressureMeterDevParameter =>
            _pressureMeterFile.GetKeyValue("PressureMeter", "dev_parameter", "")
                              .Replace("\"", "");

        #endregion

        #region DXF Canvas

        public int DxfControlWidth =>
            _dxfFile.GetKeyValue("DXF_ViewModel", "ControlWidth", 320);

        public int DxfControlHeight =>
            _dxfFile.GetKeyValue("DXF_ViewModel", "ControlHeight", 180);

        public int DxfAllowSelectedListSize =>
            _dxfFile.GetKeyValue("DXF_ViewModel", "AllowSelectedListSize", 1);

        public double DxfDrawThick =>
            _dxfFile.GetKeyValue("DXF_ViewModel", "DrawThick", 0.5);

        public bool DxfIsUseSupportLine =>
            _dxfFile.GetKeyValue("DXF_ViewModel", "IsUseSupportLine", 0) == 1;

        public int DxfCountMax =>
            _dxfFile.GetKeyValue("DXF_Settings", "DXF_Count_Max", 1);

        #endregion

        #region Laser Control

        public string LaserModule =>
            _laserControlFile.GetKeyValue("LaserControl", "Module", "Default");

        public string LaserDeviceModel =>
            _laserControlFile.GetKeyValue("LaserControl", "DeviceModel", "Default");

        #endregion

        #region ACS Control

        public string AcsIpAddress => "127.0.0.1";

        #endregion
        
        #region IO Card

        public string BoardName =>
                        _ioCardFile.GetKeyValue("IOCard", "BoardName", "DemoDevice");

        public int BoardIndex =>
            _ioCardFile.GetKeyValue("IOCard", "BoardIndex", 0);

        public int DIPortCountMax =>
            _ioCardFile.GetKeyValue("IOCard", "DIPortCountMax", 4);

        public int DOPortCountMax =>
            _ioCardFile.GetKeyValue("IOCard", "DOPortCountMax", 4);

        public int AIPortCountMax =>
            _ioCardFile.GetKeyValue("IOCard", "AIPortCountMax", 0);

        public int AOPortCountMax =>
            _ioCardFile.GetKeyValue("IOCard", "AOPortCountMax", 0);

        private ObservableCollection<string> _DIBoardName;
        private ObservableCollection<int> _DIBoardIndex;
        private ObservableCollection<string> _DOBoardName;
        private ObservableCollection<int> _DOBoardIndex;
        private ObservableCollection<string> _AIBoardName;
        private ObservableCollection<int> _AIBoardIndex;
        private ObservableCollection<string> _AOBoardName;
        private ObservableCollection<int> _AOBoardIndex;

        public ObservableCollection<string> DIBoardName => _DIBoardName;
        public ObservableCollection<int> DIBoardIndex => _DIBoardIndex;
        public ObservableCollection<string> DOBoardName => _DOBoardName;
        public ObservableCollection<int> DOBoardIndex => _DOBoardIndex;
        public ObservableCollection<string> AIBoardName => _AIBoardName;
        public ObservableCollection<int> AIBoardIndex => _AIBoardIndex;
        public ObservableCollection<string> AOBoardName => _AOBoardName;
        public ObservableCollection<int> AOBoardIndex => _AOBoardIndex;

        #endregion
    }
}
