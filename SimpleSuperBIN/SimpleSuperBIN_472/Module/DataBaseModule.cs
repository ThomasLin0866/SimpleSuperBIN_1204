using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimpleSuperbIN_472.Data;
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

        // 取得所有帳號
        public ObservableCollection<AccountModel> GetAccounts()
        {
            return _db.GetAccounts();
        }

        // 取得權限
        public ObservableCollection<AuthorityByUserLevelModel> GetAuthorityByUserLevels()
        {
            return _db.GetAuthorityByUserLevels();
        }

        // 取得 Galvo 設定
        public ObservableCollection<LCIGalvoControlModel> GetLCIGalvoControls()
        {
            return _db.GetLCIGalvoControls();
        }

        // 取得雷射設定
        public ObservableCollection<LaserSettingModel> GetLaserSettings()
        {
            return _db.GetLaserSettings();
        }

        // 取得功率量測設定
        public ObservableCollection<PWMeasurementModel> GetPWMeasurements()
        {
            return _db.GetPWMeasurements();
        }

        // 取得 DIO 設定
        public ObservableCollection<DioSettingModel> GetDioSettings()
        {
            return _db.GetDioSettings();
        }

        // 取得錯誤清單
        public ObservableCollection<ErrorListModel> GetErrorList()
        {
            return _db.GetErrorList();
        }

        // 取得量測上下限
        public ObservableCollection<GaugeLimitModel> GetGaugeLimits()
        {
            return _db.GetGaugeLimits();
        }

        // 取得馬達位置
        public ObservableCollection<MotionPositionsModel> GetMotionPositions()
        {
            return _db.GetMotionPositions();
        }

        // 取得馬達設定
        public ObservableCollection<MotionSettingModel> GetMotionSettings()
        {
            return _db.GetMotionSettings();
        }

        // 取得 Recipe 清單
        public ObservableCollection<RecipeListModel> GetRecipeList()
        {
            return _db.GetRecipeList();
        }

        // 取得統計資料
        public ObservableCollection<StatisticsModel> GetStatistics()
        {
            return _db.GetStatistics();
        }

        // 重新載入馬達位置
        public ObservableCollection<MotionPositionsModel> ReloadMotionPosition()
        {
            return _db.ReloadMotionPosition();
        }

        // CRUD for MotionPositions
        public bool UpdateMotionPosition(MotionPositionsModel model)
        {
            return _db.UpdateMotionPosition(model);
        }

        public bool InsertMotionPosition(MotionPositionsModel model)
        {
            return _db.InsertMotionPosition(model);
        }

        public bool DeleteMotionPosition(string name)
        {
            return _db.DeleteMotionPosition(name);
        }

        // CRUD for LaserSetting
        public bool UpdateLaserSetting(LaserSettingModel model)
        {
            return _db.UpdateLaserSetting(model);
        }

        public bool InsertLaserSetting(LaserSettingModel model)
        {
            return _db.InsertLaserSetting(model);
        }

        // CRUD for PWMeasurement
        public bool UpdatePWMeasurement(PWMeasurementModel model)
        {
            return _db.UpdatePWMeasurement(model);
        }

        public bool InsertPWMeasurement(PWMeasurementModel model)
        {
            return _db.InsertPWMeasurement(model);
        }

        // 刪除資料表資料
        public bool DeleteDBSetting(string sqlDBName, string name, Action<string> logAction = null)
        {
            if (!System.Enum.TryParse<KnownTable>(sqlDBName, out var table))
            {
                logAction?.Invoke($"資料表名稱 '{sqlDBName}' 不在白名單內");
                return false;
            }
            return _db.DeleteByName(table, name);
        }

        // 批次同步（Insert/Update/Delete）範例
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
                    _db.DeleteMotionPosition(dbName);
            }
        }

        // 你可以依照需求增加更多批次同步方法
    }
}