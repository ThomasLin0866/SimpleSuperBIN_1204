using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.Config;
using Win_SuperBBase_DLL.Model.SQLite;

namespace SimpleSuperbIN_472.Data
{
    /// <summary>
    /// 所有 SQLite 資料存取操作的抽象介面，
    /// 讓 ViewModel 不直接依賴資料庫實作，便於測試與替換。
    /// </summary>
    public interface ISQLiteRepository
    {
        // ── Read All ─────────────────────────────────────────────────────

        ObservableCollection<AccountModel> GetAccounts();
        ObservableCollection<AuthorityByUserLevelModel> GetAuthorityByUserLevels();
        ObservableCollection<LCIGalvoControlModel> GetLCIGalvoControls();
        ObservableCollection<LaserSettingModel> GetLaserSettings();
        ObservableCollection<PWMeasurementModel> GetPWMeasurements();
        ObservableCollection<DioSettingModel> GetDioSettings();
        ObservableCollection<ErrorListModel> GetErrorList();
        ObservableCollection<GaugeLimitModel> GetGaugeLimits();
        ObservableCollection<MotionPositionsModel> GetMotionPositions();
        ObservableCollection<MotionSettingModel> GetMotionSettings();
        ObservableCollection<RecipeListModel> GetRecipeList();
        ObservableCollection<StatisticsModel> GetStatistics();

        // ── Motion Positions CRUD ─────────────────────────────────────────

        bool InsertMotionPosition(MotionPositionsModel model);
        bool UpdateMotionPosition(MotionPositionsModel model);
        bool DeleteMotionPosition(string name);
        ObservableCollection<MotionPositionsModel> ReloadMotionPosition();

        // ── Laser Setting CRUD ────────────────────────────────────────────

        bool InsertLaserSetting(LaserSettingModel model);
        bool UpdateLaserSetting(LaserSettingModel model);

        // ── PW Measurement CRUD ───────────────────────────────────────────

        bool InsertPWMeasurement(PWMeasurementModel model);
        bool UpdatePWMeasurement(PWMeasurementModel model);

        // ── Generic Delete ────────────────────────────────────────────────

        /// <summary>
        /// 刪除指定已知安全資料表中 Name 符合的列。
        /// 僅允許白名單內的資料表名稱，防止 SQL Injection。
        /// </summary>
        bool DeleteByName(KnownTable table, string name);
    }

    /// <summary>
    /// 允許透過 <see cref="ISQLiteRepository.DeleteByName"/> 操作的資料表白名單。
    /// </summary>
    public enum KnownTable
    {
        Laser_Setting,
        PWMeasurement,
        Motion_Positions,
        Recipe_List,
        Dio_Setting,
        Error_List,
        Gauge_Limits,
        Statistics,
        LCI_Galvo_Control
    }
}
