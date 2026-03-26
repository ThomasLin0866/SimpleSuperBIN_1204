using System;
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
        private static readonly string FilesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files");

        public IniAppConfiguration()
        {
            _visionFile = new CIniFile(Path.Combine(FilesDir, "Vision.ini"));
            _pressureMeterFile = new CIniFile(Path.Combine(FilesDir, "PressureMeter.ini"));
            _dxfFile = new CIniFile(Path.Combine(FilesDir, "DXF.ini"));
            _laserControlFile = new CIniFile(Path.Combine(FilesDir, "LaserControl.ini"));
            _beamViewFile = new CIniFile(Path.Combine(FilesDir, "BeamView.ini"));
        }

        // ── Database ─────────────────────────────────────────────────────

        public string DatabasePath =>
            Path.Combine(FilesDir, "superbcon.dat");

        // ── BeamView ─────────────────────────────────────────────────────

        public bool UseBeamView =>
            _beamViewFile.GetKeyValue("BeamView", "Type", "0") == "1";

        public string BeamViewIpAddress =>
            _beamViewFile.GetKeyValue("BeamView", "IPAddress", "127.0.0.1");

        public int BeamViewPort =>
            int.Parse(_beamViewFile.GetKeyValue("BeamView", "Port", "5000"));

        // ── Vision / Camera ───────────────────────────────────────────────

        public string VisionCameraType =>
            _visionFile.GetKeyValue("CAMERA01", "Type", "OPT");

        // ── EagleView ────────────────────────────────────────────────────

        public bool UseEagleView =>
            _visionFile.GetKeyValue("EagleView", "Type", "0") == "1";

        // ── LightControl ─────────────────────────────────────────────────

        public string LightControlIpAddress =>
            _visionFile.GetKeyValue("LightControl", "IPAddress", "192.168.1.20");

        public int LightControlChannelCount =>
            int.Parse(_visionFile.GetKeyValue("LightControl", "ChannelCount", "4"));

        public int GetLightControlChannelDefault(int channelIndex) =>
            int.Parse(_visionFile.GetKeyValue("LightControl", $"Channel{channelIndex}", "0"));

        // ── PressureMeter / Serial ────────────────────────────────────────

        public bool PressureMeterNeedReconnect =>
            _pressureMeterFile.GetKeyValue("PressureMeter", "reconnect", "1") == "1";

        public string PressureMeterDevParameter =>
            _pressureMeterFile.GetKeyValue("PressureMeter", "dev_parameter", "")
                              .Replace("\"", "");

        // ── DXF Canvas ───────────────────────────────────────────────────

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

        // ── DXF Settings ─────────────────────────────────────────────────

        public int DxfCountMax =>
            _dxfFile.GetKeyValue("DXF_Settings", "DXF_Count_Max", 1);

        // ── LaserControl ─────────────────────────────────────────────────

        public string LaserModule =>
            _laserControlFile.GetKeyValue("LaserControl", "Module", "Default");

        public string LaserDeviceModel =>
            _laserControlFile.GetKeyValue("LaserControl", "DeviceModel", "Default");

        // ── Motion / ACS ─────────────────────────────────────────────────

        public string AcsIpAddress => "127.0.0.1";
    }
}
