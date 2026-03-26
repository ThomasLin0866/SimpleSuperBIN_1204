using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Diagnostics;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;

namespace SimpleSuperbIN_472.Data
{
    /// <summary>
    /// ¶°¤¤©Ò¦³ SQLite ¦s¨ת¾Þ§@¡A¹ך§@ <see cref="ISQLiteRepository"/>¡C
    /// <para>
    /// Â¾³d¡G
    /// 1. ²Î¤@÷Þ²z³s½u¦r¦ך¡]¶È¦¹¤@³B¥X²{ <c>Data Source=</c>¡^¡C
    /// 2. ´£¨Ñ¥Õ¦W³ז¦¡ DeleteByName¡A¨¾¤מ SQL Injection¡C
    /// 3. ¨C­Ó¤ט×k¥u°µ¤@¥ף¨Æ¡A¤ט«K¤י«ב´À´«¦¨ Entity Framework ©Î¨ה¥L ORM¡C
    /// </para>
    /// </summary>
    public class SQLiteRepository : ISQLiteRepository
    {
        // ¢w¢w ¥u¦³³o¸Ì×¾¹D³s½u¦r¦ך×÷®ז¦¡ ¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w
        private readonly string _connectionString;
        private readonly IMessenger _messenger;

        /// <summary>
        /// <para><paramref name="databasePath"/>¡GSQLite ÀÉ®×§¹¾ד¸פ®|¡]¨Ó¦Û IAppConfiguration.DatabasePath¡^¡C</para>
        /// <para><paramref name="messenger"/>¡G¥i¬° null¡A¶È¥Î©ף°O¿‎¿ש»~°T®§¡C</para>
        /// </summary>
        public SQLiteRepository(string databasePath, IMessenger messenger = null)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentNullException(nameof(databasePath));

            _connectionString = $"Data Source={databasePath}";
            _messenger = messenger;
        }

        // ¢w¢w ¨p¦³»²§U¡G¨ת±o¤w¶}±Ò×÷³s½u ¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w
        private SQLiteConnection OpenConnection()
        {
            var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            return conn;
        }

        // ¢w¢w ¨p¦³»²§U¡G°O¿‎¿ש»~ ¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w¢w
        private void LogError(string category, string detail, Exception ex)
        {
            _messenger?.Send(new LogMessage(LogSource.SYS, category, detail, ex.Message));
        }

        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש
        // Read All
        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש

        public ObservableCollection<AccountModel> GetAccounts()
        {
            var list = new System.Collections.Generic.List<AccountModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Account", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    int idxNo = reader.GetOrdinal("No");
                    int idxAccount = reader.GetOrdinal("Account");
                    int idxPassword = reader.GetOrdinal("Password");
                    int idxUserLevel = reader.GetOrdinal("UserLevel");
                    while (reader.Read())
                    {
                        try
                        {
                            list.Add(new AccountModel
                            {
                                No = !reader.IsDBNull(idxNo) ? reader.GetString(idxNo) : "",
                                Account = !reader.IsDBNull(idxAccount) ? reader.GetString(idxAccount) : "",
                                Password = !reader.IsDBNull(idxPassword) ? reader.GetString(idxPassword) : "",
                                UserLevel = !reader.IsDBNull(idxUserLevel) ? reader.GetString(idxUserLevel) : ""
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תAccount¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תAccount¥¢±Ñ", "", ex); }
            return new ObservableCollection<AccountModel>(list);
        }

        public ObservableCollection<AuthorityByUserLevelModel> GetAuthorityByUserLevels()
        {
            var list = new System.Collections.Generic.List<AuthorityByUserLevelModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM AuthorityByUserLevel", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new AuthorityByUserLevelModel
                            {
                                Item = !reader.IsDBNull(idxItem) ? reader.GetString(idxItem) : "",
                                Admin = !reader.IsDBNull(idxAdmin) && Convert.ToBoolean(reader.GetValue(idxAdmin)),
                                Engineer = !reader.IsDBNull(idxEngineer) && Convert.ToBoolean(reader.GetValue(idxEngineer)),
                                Operator = !reader.IsDBNull(idxOperator) && Convert.ToBoolean(reader.GetValue(idxOperator)),
                                Visible = !reader.IsDBNull(idxVisible) && Convert.ToBoolean(reader.GetValue(idxVisible))
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תAuthorityByUserLevel¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תAuthorityByUserLevel¥¢±Ñ", "", ex); }
            return new ObservableCollection<AuthorityByUserLevelModel>(list);
        }

        public ObservableCollection<LCIGalvoControlModel> GetLCIGalvoControls()
        {
            var list = new System.Collections.Generic.List<LCIGalvoControlModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM LCI_Galvo_Control", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new LCIGalvoControlModel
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
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תLCI_Galvo_Control¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תLCI_Galvo_Control¥¢±Ñ", "", ex); }
            return new ObservableCollection<LCIGalvoControlModel>(list);
        }

        public ObservableCollection<LaserSettingModel> GetLaserSettings()
        {
            var list = new System.Collections.Generic.List<LaserSettingModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Laser_Setting", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new LaserSettingModel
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
                                WaveLength = !reader.IsDBNull(idxWaveLength) ? reader.GetString(idxWaveLength) : ""
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תLaser_Setting¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תLaser_Setting¥¢±Ñ", "", ex); }
            return new ObservableCollection<LaserSettingModel>(list);
        }

        public ObservableCollection<PWMeasurementModel> GetPWMeasurements()
        {
            var list = new System.Collections.Generic.List<PWMeasurementModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM PWMeasurement", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new PWMeasurementModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                StartPW = !reader.IsDBNull(idxStartPW) ? reader.GetDouble(idxStartPW) : 0,
                                EndPW = !reader.IsDBNull(idxEndPW) ? reader.GetDouble(idxEndPW) : 0,
                                IncrementalPW = !reader.IsDBNull(idxIncrementalPW) ? reader.GetDouble(idxIncrementalPW) : 0,
                                EmittedTime = !reader.IsDBNull(idxEmittedTime) ? reader.GetDouble(idxEmittedTime) : 0,
                                MeasurementTime = !reader.IsDBNull(idxMeasurementTime) ? reader.GetDouble(idxMeasurementTime) : 0,
                                PWLimits = !reader.IsDBNull(idxPWLimits) ? reader.GetDouble(idxPWLimits) : 0,
                                CoolingTime = !reader.IsDBNull(idxCoolingTime) ? reader.GetDouble(idxCoolingTime) : 0
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תPWMeasurement¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תPWMeasurement¥¢±Ñ", "", ex); }
            return new ObservableCollection<PWMeasurementModel>(list);
        }

        public ObservableCollection<DioSettingModel> GetDioSettings()
        {
            var list = new System.Collections.Generic.List<DioSettingModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Dio_Setting", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new DioSettingModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Type = !reader.IsDBNull(idxType) ? reader.GetString(idxType) : "",
                                Inverse = !reader.IsDBNull(idxInverse) ? reader.GetInt32(idxInverse) : 0,
                                Delay = !reader.IsDBNull(idxDelay) ? reader.GetDouble(idxDelay) : 0,
                                Reset = !reader.IsDBNull(idxReset) ? reader.GetInt32(idxReset) : 0,
                                Count = !reader.IsDBNull(idxCount) ? reader.GetDouble(idxCount) : 0,
                                Init = !reader.IsDBNull(idxInit) ? reader.GetInt32(idxInit) : 0
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תDio_Setting¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תDio_Setting¥¢±Ñ", "", ex); }
            return new ObservableCollection<DioSettingModel>(list);
        }

        public ObservableCollection<ErrorListModel> GetErrorList()
        {
            var list = new System.Collections.Generic.List<ErrorListModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Error_List", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new ErrorListModel
                            {
                                Code = !reader.IsDBNull(idxCode) ? reader.GetInt32(idxCode) : 0,
                                Level = !reader.IsDBNull(idxLevel) ? reader.GetString(idxLevel) : "",
                                Action = !reader.IsDBNull(idxAction) ? reader.GetString(idxAction) : "",
                                Type = !reader.IsDBNull(idxType) ? reader.GetString(idxType) : "",
                                Descriptions = !reader.IsDBNull(idxDescriptions) ? reader.GetString(idxDescriptions) : ""
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תError_List¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תError_List¥¢±Ñ", "", ex); }
            return new ObservableCollection<ErrorListModel>(list);
        }

        public ObservableCollection<GaugeLimitModel> GetGaugeLimits()
        {
            var list = new System.Collections.Generic.List<GaugeLimitModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Gauge_Limits", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxHigh = reader.GetOrdinal("High");
                    int idxLow = reader.GetOrdinal("Low");
                    while (reader.Read())
                    {
                        try
                        {
                            list.Add(new GaugeLimitModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                High = !reader.IsDBNull(idxHigh) ? reader.GetDouble(idxHigh) : 0,
                                Low = !reader.IsDBNull(idxLow) ? reader.GetDouble(idxLow) : 0
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תGauge_Limits¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תGauge_Limits¥¢±Ñ", "", ex); }
            return new ObservableCollection<GaugeLimitModel>(list);
        }

        public ObservableCollection<MotionPositionsModel> GetMotionPositions()
        {
            var list = new System.Collections.Generic.List<MotionPositionsModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Motion_Positions", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new MotionPositionsModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Position_x = !reader.IsDBNull(idxPosition_x) ? reader.GetDouble(idxPosition_x) : 0,
                                Position_y = !reader.IsDBNull(idxPosition_y) ? reader.GetDouble(idxPosition_y) : 0,
                                Position_z = !reader.IsDBNull(idxPosition_z) ? reader.GetDouble(idxPosition_z) : 0,
                                Position_r = !reader.IsDBNull(idxPosition_r) ? reader.GetDouble(idxPosition_r) : 0,
                                Position_t1 = !reader.IsDBNull(idxPosition_t1) ? reader.GetDouble(idxPosition_t1) : 0,
                                Type = !reader.IsDBNull(idxType) ? reader.GetInt32(idxType) : 0,
                                Deletable = !reader.IsDBNull(idxDeletable) ? Convert.ToBoolean(reader.GetValue(idxDeletable)) : true
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תMotion_Positions¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תMotion_Positions¥¢±Ñ", "", ex); }
            return new ObservableCollection<MotionPositionsModel>(list);
        }

        public ObservableCollection<MotionSettingModel> GetMotionSettings()
        {
            var list = new System.Collections.Generic.List<MotionSettingModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Motion_Setting", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new MotionSettingModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Type = !reader.IsDBNull(idxType) ? reader.GetString(idxType) : "",
                                Axis_idx = !reader.IsDBNull(idxAxis_idx) ? reader.GetString(idxAxis_idx) : "",
                                Inverse = !reader.IsDBNull(idxInverse) ? reader.GetInt32(idxInverse) : 0,
                                Count = !reader.IsDBNull(idxCount) ? reader.GetDouble(idxCount) : 0
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תMotion_Setting¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תMotion_Setting¥¢±Ñ", "", ex); }
            return new ObservableCollection<MotionSettingModel>(list);
        }

        public ObservableCollection<RecipeListModel> GetRecipeList()
        {
            var list = new System.Collections.Generic.List<RecipeListModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Recipe_List", conn))
                using (var reader = cmd.ExecuteReader())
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
                            list.Add(new RecipeListModel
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
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תRecipe_List¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תRecipe_List¥¢±Ñ", "", ex); }
            return new ObservableCollection<RecipeListModel>(list);
        }

        public ObservableCollection<StatisticsModel> GetStatistics()
        {
            var list = new System.Collections.Generic.List<StatisticsModel>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand("SELECT * FROM Statistics", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    int idxName = reader.GetOrdinal("Name");
                    int idxValue = reader.GetOrdinal("Value");
                    int idxLimits = reader.GetOrdinal("Limits");
                    while (reader.Read())
                    {
                        try
                        {
                            list.Add(new StatisticsModel
                            {
                                Name = !reader.IsDBNull(idxName) ? reader.GetString(idxName) : "",
                                Value = !reader.IsDBNull(idxValue) ? reader.GetInt32(idxValue) : 0,
                                Limits = !reader.IsDBNull(idxLimits) ? reader.GetInt32(idxLimits) : 0
                            });
                        }
                        catch (Exception ex) { LogError("Å×¨תStatistics¸ך®Æ¦C¿ש»~", "", ex); }
                    }
                }
            }
            catch (Exception ex) { LogError("Å×¨תStatistics¥¢±Ñ", "", ex); }
            return new ObservableCollection<StatisticsModel>(list);
        }

        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש
        // Motion Positions CRUD
        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש

        public bool InsertMotionPosition(MotionPositionsModel model)
        {
            const string sql = @"INSERT INTO Motion_Positions
             (Name, Position_x, Position_y, Position_z, Position_r, Position_t1, Type, Deletable)
          VALUES (@Name, @Position_x, @Position_y, @Position_z, @Position_r, @Position_t1, @Type, @Deletable)";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", model.Name ?? "");
                    cmd.Parameters.AddWithValue("@Position_x", model.Position_x);
                    cmd.Parameters.AddWithValue("@Position_y", model.Position_y);
                    cmd.Parameters.AddWithValue("@Position_z", model.Position_z);
                    cmd.Parameters.AddWithValue("@Position_r", model.Position_r);
                    cmd.Parameters.AddWithValue("@Position_t1", model.Position_t1);
                    cmd.Parameters.AddWithValue("@Type", model.Type);
                    cmd.Parameters.AddWithValue("@Deletable", model.Deletable ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
                return true;
            }
            catch (Exception ex) { LogError("¼g¤JMotion_Positions¸ך®Æ¦C¿ש»~", model.Name, ex); return false; }
        }

        // ²¾°£ÂÂ×÷ ReloadMotionPosition¡A§ן¬°¼Ð·Ç¦^¶Ç¥‏³¡¸ך®Æ
        public ObservableCollection<MotionPositionsModel> ReloadMotionPosition()
        {
            return GetMotionPositions();
        }

        public bool UpdateMotionPosition(MotionPositionsModel model)
        {
            const string sql = @"UPDATE Motion_Positions
         SET Position_x=@Position_x, Position_y=@Position_y, Position_z=@Position_z,
     Position_r=@Position_r, Position_t1=@Position_t1, Type=@Type, Deletable=@Deletable
       WHERE Name=@Name";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Position_x", model.Position_x);
                    cmd.Parameters.AddWithValue("@Position_y", model.Position_y);
                    cmd.Parameters.AddWithValue("@Position_z", model.Position_z);
                    cmd.Parameters.AddWithValue("@Position_r", model.Position_r);
                    cmd.Parameters.AddWithValue("@Position_t1", model.Position_t1);
                    cmd.Parameters.AddWithValue("@Type", model.Type);
                    cmd.Parameters.AddWithValue("@Deletable", model.Deletable ? 1 : 0);
                    cmd.Parameters.AddWithValue("@Name", model.Name ?? "");
                    cmd.ExecuteNonQuery();
                }
                return true;
            }
            catch (Exception ex) { LogError("§ף·sMotion_Positions¸ך®Æ¦C¿ש»~", model.Name, ex); return false; }
        }

        public bool DeleteMotionPosition(string name)
        {
            const string sql = "DELETE FROM Motion_Positions WHERE Name=@Name AND (Deletable=1)";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", name ?? "");
                    int affected = cmd.ExecuteNonQuery();
                    if (affected == 0)
                    {
                        _messenger?.Send(new LogMessage(LogSource.SYS, "§R°£Motion_Positions¸ך®Æ¦C¥¼°ץ¦ז",
                     $"Name='{name}' ¤£¦s¦b©Î Deletable=0", ""));
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex) { LogError("§R°£Motion_Positions¸ך®Æ¦C¿ש»~", name, ex); return false; }
        }

        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש
        // Laser Setting CRUD
        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש

        public bool InsertLaserSetting(LaserSettingModel model)
        {
            const string sql = @"INSERT INTO Laser_Setting
  (Name, LaserPower, LaserEnergy, LaserRepetitionRate, LaserPulseDuration,
    LaserTriggerType, LaserBurstType, LaserBurstCount, PfcFile, AttnValue, WaveLength)
           VALUES (@Name, @LaserPower, @LaserEnergy, @LaserRepetitionRate, @LaserPulseDuration,
           @LaserTriggerType, @LaserBurstType, @LaserBurstCount, @PfcFile, @AttnValue, @WaveLength)";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    BindLaserSettingParams(cmd, model);
                    cmd.ExecuteNonQuery();
                }
                return true;
            }
            catch (Exception ex) { LogError("¼g¤JLaser_Setting¸ך®Æ¦C¿ש»~", model.Name, ex); return false; }
        }

        public bool UpdateLaserSetting(LaserSettingModel model)
        {
            const string sql = @"UPDATE Laser_Setting
    SET LaserPower=@LaserPower, LaserEnergy=@LaserEnergy, LaserRepetitionRate=@LaserRepetitionRate,
  LaserPulseDuration=@LaserPulseDuration, LaserTriggerType=@LaserTriggerType,
       LaserBurstType=@LaserBurstType, LaserBurstCount=@LaserBurstCount,
         PfcFile=@PfcFile, AttnValue=@AttnValue, WaveLength=@WaveLength
                WHERE Name=@Name";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    BindLaserSettingParams(cmd, model);
                    cmd.ExecuteNonQuery();
                }
                return true;
            }
            catch (Exception ex) { LogError("§ף·sLaser_Setting¸ך®Æ¦C¿ש»~", model.Name, ex); return false; }
        }

        private static void BindLaserSettingParams(SQLiteCommand cmd, LaserSettingModel model)
        {
            cmd.Parameters.AddWithValue("@Name", model.Name ?? "");
            cmd.Parameters.AddWithValue("@LaserPower", model.LaserPower);
            cmd.Parameters.AddWithValue("@LaserEnergy", model.LaserEnergy);
            cmd.Parameters.AddWithValue("@LaserRepetitionRate", model.LaserRepetitionRate);
            cmd.Parameters.AddWithValue("@LaserPulseDuration", model.LaserPulseDuration);
            cmd.Parameters.AddWithValue("@LaserTriggerType", model.LaserTriggerType);
            cmd.Parameters.AddWithValue("@LaserBurstType", model.LaserBurstType ?? "");
            cmd.Parameters.AddWithValue("@LaserBurstCount", model.LaserBurstCount);
            cmd.Parameters.AddWithValue("@PfcFile", model.PfcFile ?? "");
            cmd.Parameters.AddWithValue("@AttnValue", model.AttnValue);
            cmd.Parameters.AddWithValue("@WaveLength", model.WaveLength ?? "");
        }

        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש
        // PW Measurement CRUD
        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש

        public bool InsertPWMeasurement(PWMeasurementModel model)
        {
            const string sql = @"INSERT INTO PWMeasurement
                (Name, StartPW, EndPW, IncrementalPW, EmittedTime, MeasurementTime, PWLimits, CoolingTime)
                VALUES (@Name, @StartPW, @EndPW, @IncrementalPW, @EmittedTime, @MeasurementTime, @PWLimits, @CoolingTime)";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    BindPWMeasurementParams(cmd, model);
                    cmd.ExecuteNonQuery();
                }
                return true;
            }
            catch (Exception ex) { LogError("¼g¤JPWMeasurement¸ך®Æ¦C¿ש»~", model.Name, ex); return false; }
        }

        public bool UpdatePWMeasurement(PWMeasurementModel model)
        {
            const string sql = @"UPDATE PWMeasurement
       SET StartPW=@StartPW, EndPW=@EndPW, IncrementalPW=@IncrementalPW,
          EmittedTime=@EmittedTime, MeasurementTime=@MeasurementTime,
         PWLimits=@PWLimits, CoolingTime=@CoolingTime
        WHERE Name=@Name";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    BindPWMeasurementParams(cmd, model);
                    cmd.ExecuteNonQuery();
                }
                return true;
            }
            catch (Exception ex) { LogError("§ף·sPWMeasurement¸ך®Æ¦C¿ש»~", model.Name, ex); return false; }
        }

        private static void BindPWMeasurementParams(SQLiteCommand cmd, PWMeasurementModel model)
        {
            cmd.Parameters.AddWithValue("@Name", model.Name ?? "");
            cmd.Parameters.AddWithValue("@StartPW", model.StartPW);
            cmd.Parameters.AddWithValue("@EndPW", model.EndPW);
            cmd.Parameters.AddWithValue("@IncrementalPW", model.IncrementalPW);
            cmd.Parameters.AddWithValue("@EmittedTime", model.EmittedTime);
            cmd.Parameters.AddWithValue("@MeasurementTime", model.MeasurementTime);
            cmd.Parameters.AddWithValue("@PWLimits", model.PWLimits);
            cmd.Parameters.AddWithValue("@CoolingTime", model.CoolingTime);
        }

        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש
        // Generic Delete¡]¥Õ¦W³ז¨¾ SQL Injection¡^
        // שששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששששש

        public bool DeleteByName(KnownTable table, string name)
        {
            // ¨Ï¥Î enum Âא´«¸ך®Æ×ם¦W¡AÁ×§K¦r¦ך«ק±µ³y¦¨ SQL Injection
            string tableName = table.ToString();
            string sql = $"DELETE FROM {tableName} WHERE Name=@Name";
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", name ?? "");
                    int affected = cmd.ExecuteNonQuery();
                    if (affected == 0)
                    {
                        _messenger?.Send(new LogMessage(LogSource.SYS,
                 $"§R°£{tableName}¸ך®Æ¦C¥¼°ץ¦ז",
                            $"Name='{name}' ¤£¦s¦b", ""));
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex) { LogError($"§R°£{tableName}¸ך®Æ¦C¿ש»~", name, ex); return false; }
        }
    }
}
