using SimpleSuperbIN_472.Data;
using SimpleSuperbIN_472.ViewModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Win_SuperBBase_DLL.Model.SQLite;

namespace SimpleSuperbIN_472.Module
{
    public class DataBaseModule
    {
        private readonly ISQLiteRepository _db;
        private readonly string _dbPath;

        public DataBaseModule(ISQLiteRepository db, string dbPath)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _dbPath = dbPath;
        }

        public bool IsDatabaseReady()
        {
            return _db != null && File.Exists(_dbPath);
        }

        #region Get & Reload Data

        public ObservableCollection<AccountModel> ReloadAccounts() => _db.GetAccounts();
        public ObservableCollection<AuthorityByUserLevelModel> ReloadAuthorityByUserLevels() => _db.GetAuthorityByUserLevels();
        public ObservableCollection<LCIGalvoControlModel> ReloadLCIGalvoControls() => _db.GetLCIGalvoControls();
        public ObservableCollection<LaserSettingModel> ReloadLaserSettings() => _db.GetLaserSettings();
        public ObservableCollection<PWMeasurementModel> ReloadPWMeasurements() => _db.GetPWMeasurements();
        public ObservableCollection<DioSettingModel> ReloadDioSettings() => _db.GetDioSettings();
        public ObservableCollection<ErrorListModel> ReloadErrorList() => _db.GetErrorList();
        public ObservableCollection<GaugeLimitModel> ReloadGaugeLimits() => _db.GetGaugeLimits();
        public ObservableCollection<MotionPositionsModel> ReloadMotionPositions() => _db.GetMotionPositions();
        public ObservableCollection<MotionSettingModel> ReloadMotionSettings() => _db.GetMotionSettings();
        public ObservableCollection<RecipeListModel> ReloadRecipeList() => _db.GetRecipeList();
        public ObservableCollection<StatisticsModel> ReloadStatistics() => _db.GetStatistics();

        public ObservableCollection<AccountModel> GetAccounts() => _db.GetAccounts();
        public ObservableCollection<AuthorityByUserLevelModel> GetAuthorityByUserLevels() => _db.GetAuthorityByUserLevels();
        public ObservableCollection<LCIGalvoControlModel> GetLCIGalvoControls() => _db.GetLCIGalvoControls();
        public ObservableCollection<LaserSettingModel> GetLaserSettings() => _db.GetLaserSettings();
        public ObservableCollection<PWMeasurementModel> GetPWMeasurements() => _db.GetPWMeasurements();
        public ObservableCollection<DioSettingModel> GetDioSettings() => _db.GetDioSettings();
        public ObservableCollection<ErrorListModel> GetErrorList() => _db.GetErrorList();
        public ObservableCollection<GaugeLimitModel> GetGaugeLimits() => _db.GetGaugeLimits();
        public ObservableCollection<MotionPositionsModel> GetMotionPositions() => _db.GetMotionPositions();
        public ObservableCollection<MotionSettingModel> GetMotionSettings() => _db.GetMotionSettings();
        public ObservableCollection<RecipeListModel> GetRecipeList() => _db.GetRecipeList();
        public ObservableCollection<StatisticsModel> GetStatistics() => _db.GetStatistics();

        #endregion

        #region Add / Delete / Copy / Update

        public bool DatabaseFileExists() => File.Exists(_dbPath);

        /// <summary>
        /// 刪除指定資料表（白名單）中 Name 符合的資料列。
        /// </summary>
        /// <param name="sqlDBName">資料表名稱（需為 KnownTable enum 名稱）</param>
        /// <param name="name">要刪除的 Name 欄位值</param>
        /// <param name="logAction">可選的日誌回報</param>
        /// <returns>刪除是否成功</returns>
        public bool DeleteDBSetting(string sqlDBName, string name, Action<string> logAction = null)
        {
            if (!System.Enum.TryParse<KnownTable>(sqlDBName, out var table))
            {
                logAction?.Invoke($"資料表名稱 '{sqlDBName}' 不在白名單內");
                return false;
            }
            return _db.DeleteByName(table, name);
        }

        public bool AddLaserSetting(LaserSettingModel model) => _db.InsertLaserSetting(model);
        public bool UpdateLaserSetting(LaserSettingModel model) => _db.UpdateLaserSetting(model);
        public bool DeleteLaserSetting(string name) => DeleteDBSetting("Laser_Setting", name);

        public bool AddPWMeasurement(PWMeasurementModel model) => _db.InsertPWMeasurement(model);
        public bool UpdatePWMeasurement(PWMeasurementModel model) => _db.UpdatePWMeasurement(model);
        public bool DeletePWMeasurement(string name) => DeleteDBSetting("PWMeasurement", name);

        public bool AddMotionPosition(MotionPositionsModel model) => _db.InsertMotionPosition(model);
        public bool UpdateMotionPosition(MotionPositionsModel model) => _db.UpdateMotionPosition(model);
        public bool DeleteMotionPosition(string name) => DeleteDBSetting("Motion_Positions", name);

        public bool CopyLaserSetting(string sourceName, string newName)
        {
            var src = _db.GetLaserSettings().FirstOrDefault(x => x.Name == sourceName);
            if (src == null) return false;
            var copy = new LaserSettingModel
            {
                Name = newName,
                LaserPower = src.LaserPower,
                LaserEnergy = src.LaserEnergy,
                LaserRepetitionRate = src.LaserRepetitionRate,
                LaserPulseDuration = src.LaserPulseDuration,
                LaserTriggerType = src.LaserTriggerType,
                LaserBurstType = src.LaserBurstType,
                LaserBurstCount = src.LaserBurstCount,
                PfcFile = src.PfcFile,
                AttnValue = src.AttnValue,
                WaveLength = src.WaveLength
            };
            return _db.InsertLaserSetting(copy);
        }

        #endregion

        #region Data check and unique name generation

        public bool IsLaserSettingNameExists(string name) => _db.GetLaserSettings().Any(x => x.Name == name);
        public bool IsMotionPositionNameExists(string name) => _db.GetMotionPositions().Any(x => x.Name == name);
        public bool IsPWMeasurementNameExists(string name) => _db.GetPWMeasurements().Any(x => x.Name == name);

        #endregion

        #region Data Sync

        public void SyncLaserSettings(IEnumerable<LaserSettingModel> memoryList)
        {
            var dbNames = _db.GetLaserSettings().Select(x => x.Name).ToList();
            var memoryNames = memoryList.Select(x => x.Name).ToList();
            foreach (var model in memoryList)
            {
                if (dbNames.Contains(model.Name))
                    _db.UpdateLaserSetting(model);
                else
                    _db.InsertLaserSetting(model);
            }
            foreach (var dbName in dbNames)
            {
                if (!memoryNames.Contains(dbName))
                    DeleteLaserSetting(dbName);
            }
        }

        public void SyncPWMeasurements(IEnumerable<PWMeasurementModel> memoryList)
        {
            var dbNames = _db.GetPWMeasurements().Select(x => x.Name).ToList();
            var memoryNames = memoryList.Select(x => x.Name).ToList();
            foreach (var model in memoryList)
            {
                if (dbNames.Contains(model.Name))
                    _db.UpdatePWMeasurement(model);
                else
                    _db.InsertPWMeasurement(model);
            }
            foreach (var dbName in dbNames)
            {
                if (!memoryNames.Contains(dbName))
                    DeletePWMeasurement(dbName);
            }
        }

        public void SyncMotionPositions(IEnumerable<MotionPositionsModel> memoryList)
        {
            var dbNames = _db.GetMotionPositions().Select(x => x.Name).ToList();
            var memoryNames = memoryList.Select(x => x.Name).ToList();
            foreach (var model in memoryList)
            {
                if (dbNames.Contains(model.Name))
                    _db.UpdateMotionPosition(model);
                else
                    _db.InsertMotionPosition(model);
            }
            foreach (var dbName in dbNames)
            {
                if (!memoryNames.Contains(dbName))
                    DeleteMotionPosition(dbName);
            }
        }

        public void SyncRecipeList(IEnumerable<RecipeListModel> memoryList)
        {
            var dbNames = _db.GetRecipeList().Select(x => x.Name).ToList();
            var memoryNames = memoryList.Select(x => x.Name).ToList();
            foreach (var model in memoryList)
            {
                if (dbNames.Contains(model.Name))
                    ; // 若有 UpdateRecipeList 可呼叫
                else
                    ; // 若有 InsertRecipeList 可呼叫
            }
            foreach (var dbName in dbNames)
            {
                if (!memoryNames.Contains(dbName))
                    DeleteDBSetting("Recipe_List", dbName);
            }
        }

        #endregion

        #region Load Data to ViewModel

        public void LoadAllData(MainWindowViewModel vm)
        {
            vm.AccountDatas = ReloadAccounts();
            vm.AuthorityByUserLevelDatas = ReloadAuthorityByUserLevels();
            vm.LCIGalvoControlDatas = ReloadLCIGalvoControls();
            vm.LaserSettingDatas = ReloadLaserSettings();
            vm.PWMeasurementDatas = ReloadPWMeasurements();
            vm.DioSettingDatas = ReloadDioSettings();
            vm.ErrorListDatas = ReloadErrorList();
            vm.GaugeLimitDatas = ReloadGaugeLimits();
            vm.MotionPositionsDatas = ReloadMotionPositions();
            vm.MotionSettingDatas = ReloadMotionSettings();
            vm.RecipeListDatas = ReloadRecipeList();
            vm.StatisticsDatas = ReloadStatistics();
        }

        #endregion

    }
}