using System.Collections.ObjectModel;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472.Configuration
{
    public interface IAppConfiguration
    {
        // ── Database ─────────────────────────────────────────────────────
        /// <summary>SQLite 資料庫檔案的完整路徑</summary>
        string DatabasePath { get; }

        // ── BeamView (BeamView.ini) ───────────────────────────────────────
        /// <summary>是否啟用 BeamView 功能</summary>
        bool UseBeamView { get; }
        /// <summary>BeamView TCP 連線 IP（保留供未來擴充）</summary>
        string BeamViewIpAddress { get; }
        /// <summary>BeamView TCP 連線 Port（保留供未來擴充）</summary>
        int BeamViewPort { get; }
        /// <summary>BeamView 相關設定的 ini 檔案物件，提供存取 ini 檔內容的功能。</summary>
        CIniFile BeamViewFile { get; }

        // ── EnergyMax (EnergyMax.ini) ───────────────────────────────────────
        /// <summary>是否啟用 EnergyMax 功能</summary>
        bool UseEnergyMax { get; }
        /// <summary>EnergyMax 相關設定的 ini 檔案物件，提供存取 ini 檔內容的功能。</summary>
        CIniFile EnergyMaxFile { get; }

        // ── Vision / Camera (Vision.ini → CAMERA01) ───────────────────────
        /// <summary>Vision 相機類型，例如 "OPT"</summary>
        string VisionCameraType { get; }

        // ── EagleView / RealSense (Vision.ini → EagleView) ───────────────
        /// <summary>是否啟用 EagleView（Intel RealSense）</summary>
        bool UseEagleView { get; }

        // ── LightControl (Vision.ini → LightControl) ─────────────────────
        /// <summary>OPT 光源控制器 IP</summary>
        string LightControlIpAddress { get; }
        /// <summary>光源控制通道數</summary>
        int LightControlChannelCount { get; }
        /// <summary>各通道預設亮度值（index 0~3）</summary>
        int GetLightControlChannelDefault(int channelIndex);

        // ── PressureMeter / Serial (PressureMeter.ini) ────────────────────
        /// <summary>序列埠斷線後是否自動重連</summary>
        bool PressureMeterNeedReconnect { get; }
        /// <summary>
        /// 裝置參數字串，格式：COM10;9600;0;0;1,2,...;1,1,...
        /// </summary>
        string PressureMeterDevParameter { get; }

        // ── DXF Canvas (DXF.ini → DXF_ViewModel) ─────────────────────────
        /// <summary>DXF Canvas 控制項寬度（像素）</summary>
        int DxfControlWidth { get; }
        /// <summary>DXF Canvas 控制項高度（像素）</summary>
        int DxfControlHeight { get; }
        /// <summary>允許選取的最大物件數</summary>
        int DxfAllowSelectedListSize { get; }
        /// <summary>線條繪製粗細</summary>
        double DxfDrawThick { get; }
        /// <summary>是否顯示輔助線</summary>
        bool DxfIsUseSupportLine { get; }

        // ── DXF Settings (DXF.ini → DXF_Settings) ────────────────────────
        /// <summary>DXF Canvas 最大數量上限</summary>
        int DxfCountMax { get; }

        // ── LaserControl (LaserControl.ini → LaserControl) ───────────────
        /// <summary>雷射模組名稱，例如 "Default"</summary>
        string LaserModule { get; }
        /// <summary>雷射裝置型號，例如 "Default"</summary>
        string LaserDeviceModel { get; }

        // ── Motion / ACS（保留供未來 ini 擴充） ──────────────────────────
        /// <summary>ACS 控制器 IP</summary>
        string AcsIpAddress { get; }

        // ── IO Card ──────────────────────────
        string BoardName { get; }
        int BoardIndex { get; }
        int DIPortCountMax { get; }
        ObservableCollection<string> DIBoardName { get; }
        ObservableCollection<int> DIBoardIndex { get; }
        int DOPortCountMax { get; }
        ObservableCollection<string> DOBoardName { get; }
        ObservableCollection<int> DOBoardIndex { get; }
        int AIPortCountMax { get; }
        ObservableCollection<string> AIBoardName { get; }
        ObservableCollection<int> AIBoardIndex { get; }
        int AOPortCountMax { get; }
        ObservableCollection<string> AOBoardName { get; }
        ObservableCollection<int> AOBoardIndex { get; }
    }
}
