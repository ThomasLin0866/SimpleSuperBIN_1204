using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using Win_SuperBBase_DLL.Model.SQLite;
using Win_SuperBBase_DLL.ViewModel;
using Win_SuperBBase_DLL.Helpers;

namespace SimpleSuperBIN_472.ViewModel
{
    public class DataBaseWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "DataBaseWindowViewModel";
        private readonly IMessenger _Messenger;

        public DataBaseWindowViewModel(IMessenger messenger)
        {
            _Messenger = messenger;

            DBTableList = new ObservableCollection<string>
            {
                "Account",
                "AuthorityByUserLevel",
                "LCIGalvoControl",
                "LaserSetting",
                "PWMeasurement",
                "DioSetting",
                "ErrorList",
                "GaugeLimit",
                "MotionPositions",
                "MotionSetting",
                "RecipeList",
                "Statistics"
            };
            SelectedDBTableListItem = DBTableList[0];

            CloseWindowCommand = new RelayCommand(_ =>
            {
                CloseWindow?.Invoke();
            });
        }

        #region Fields

        public event Action CloseWindow;

        private ObservableCollection<string> _DBTableList = new ObservableCollection<string>();
        private string _SelectedDBTableListItem;

        private ObservableCollection<AccountModel> _AccountDatas = new ObservableCollection<AccountModel>();
        private ObservableCollection<AuthorityByUserLevelModel> _AuthorityByUserLevelDatas = new ObservableCollection<AuthorityByUserLevelModel>();
        private ObservableCollection<LCIGalvoControlModel> _LCIGalvoControlDatas = new ObservableCollection<LCIGalvoControlModel>();
        private ObservableCollection<LaserSettingModel> _LaserSettingDatas = new ObservableCollection<LaserSettingModel>();
        private ObservableCollection<PWMeasurementModel> _PWMeasurementDatas = new ObservableCollection<PWMeasurementModel>();
        private ObservableCollection<DioSettingModel> _DioSettingDatas = new ObservableCollection<DioSettingModel>();
        private ObservableCollection<ErrorListModel> _ErrorListDatas = new ObservableCollection<ErrorListModel>();
        private ObservableCollection<GaugeLimitModel> _GaugeLimitDatas = new ObservableCollection<GaugeLimitModel>();
        private ObservableCollection<MotionPositionsModel> _MotionPositionsDatas = new ObservableCollection<MotionPositionsModel>();
        private ObservableCollection<MotionSettingModel> _MotionSettingDatas = new ObservableCollection<MotionSettingModel>();
        private ObservableCollection<RecipeListModel> _RecipeListDatas = new ObservableCollection<RecipeListModel>();
        private ObservableCollection<StatisticsModel> _StatisticsDatas = new ObservableCollection<StatisticsModel>();

        #endregion

        #region Properties

        public ObservableCollection<string> DBTableList { get => _DBTableList; set { _DBTableList = value; OnPropertyChanged(nameof(DBTableList)); } }
        public string SelectedDBTableListItem
        { 
            get => _SelectedDBTableListItem; 
            set 
            {
                _SelectedDBTableListItem = value;
                OnPropertyChanged(nameof(SelectedDBTableListItem));
                OnPropertyChanged(nameof(SelectedDBTableListSelectedIndex));
            } 
        }
        public int SelectedDBTableListSelectedIndex 
        { 
            get => DBTableList.IndexOf(SelectedDBTableListItem); 
            set
            { 
                SelectedDBTableListItem = DBTableList[value]; 
                OnPropertyChanged(nameof(SelectedDBTableListSelectedIndex)); 
            }
        }

        public ObservableCollection<AccountModel> AccountDatas { get => _AccountDatas; set { _AccountDatas = value; OnPropertyChanged(nameof(AccountDatas)); } }
        public ObservableCollection<AuthorityByUserLevelModel> AuthorityByUserLevelDatas { get => _AuthorityByUserLevelDatas; set { _AuthorityByUserLevelDatas = value; OnPropertyChanged(nameof(AuthorityByUserLevelDatas)); } }
        public ObservableCollection<LCIGalvoControlModel> LCIGalvoControlDatas { get => _LCIGalvoControlDatas; set { _LCIGalvoControlDatas = value; OnPropertyChanged(nameof(LCIGalvoControlDatas)); } }
        public ObservableCollection<LaserSettingModel> LaserSettingDatas { get => _LaserSettingDatas; set { _LaserSettingDatas = value; OnPropertyChanged(nameof(LaserSettingDatas)); } }
        public ObservableCollection<PWMeasurementModel> PWMeasurementDatas { get => _PWMeasurementDatas; set { _PWMeasurementDatas = value; OnPropertyChanged(nameof(PWMeasurementDatas)); } }
        public ObservableCollection<DioSettingModel> DioSettingDatas { get => _DioSettingDatas; set { _DioSettingDatas = value; OnPropertyChanged(nameof(DioSettingDatas)); } }
        public ObservableCollection<ErrorListModel> ErrorListDatas { get => _ErrorListDatas; set { _ErrorListDatas = value; OnPropertyChanged(nameof(ErrorListDatas)); } }
        public ObservableCollection<GaugeLimitModel> GaugeLimitDatas { get => _GaugeLimitDatas; set { _GaugeLimitDatas = value; OnPropertyChanged(nameof(GaugeLimitDatas)); } }
        public ObservableCollection<MotionPositionsModel> MotionPositionsDatas { get => _MotionPositionsDatas; set { _MotionPositionsDatas = value; OnPropertyChanged(nameof(MotionPositionsDatas)); } }
        public ObservableCollection<MotionSettingModel> MotionSettingDatas { get => _MotionSettingDatas; set { _MotionSettingDatas = value; OnPropertyChanged(nameof(MotionSettingDatas)); } }
        public ObservableCollection<RecipeListModel> RecipeListDatas { get => _RecipeListDatas; set { _RecipeListDatas = value; OnPropertyChanged(nameof(RecipeListDatas)); } }
        public ObservableCollection<StatisticsModel> StatisticsDatas { get => _StatisticsDatas; set { _StatisticsDatas = value; OnPropertyChanged(nameof(StatisticsDatas)); } }

        #endregion

        #region Commands

        public RelayCommand CloseWindowCommand { get; private set; }

        #endregion

    }
}
