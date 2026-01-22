using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection.Emit;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    public class ErrorCodeAlertWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "ErrorCodeAlertWindowViewModel";
        private readonly IMessenger _Messenger;
        public ErrorCodeAlertWindowViewModel(IMessenger messenger)
        {
            _Messenger = messenger;

            ErrorCodeDatas = new ObservableCollection<ErrorCodeModel>();

            CloseWindowCommand = new RelayCommand(_ =>
            {
                ErrorCodeDatas.Clear();
                CloseWindow?.Invoke();
            });

            HOMECommand = new RelayCommand(_ =>
            {
                _Messenger?.Send(new LogMessage(ModelName, LogLevel.Warning, "SetAxes", $"HOME"));
            });

            EnableAxesCommand = new RelayCommand(_ =>
            {
                _Messenger?.Send(new LogMessage(ModelName, LogLevel.Warning, "SetAxes", $"Enable Axes"));
            });
        }

        #region Fields

        public event Action CloseWindow;
        public event Action<bool?> RequestClose;
        private string _AlertMessage;
        private bool _IsOKPressed = false;
        private int _Top = 0;
        private int _Left = 0;
        private int _ButtonType = 0;
        private bool _UseCancelButton = false;
        private bool _UseOKButton = true;

        private LogModel _LogEntry;

        private bool _IsBuzzer = false;
        private bool _IsDoorCheckByPass = false;
        private bool _IsErrorCheckByPass = false;

        private ObservableCollection<ErrorCodeModel> _ErrorCodeDatas;
        private ErrorCodeModel _SelectedErrorCodePreview;

        #endregion


        #region Properties

        public ObservableCollection<ErrorCodeModel> ErrorCodeDatas
        {
            get => _ErrorCodeDatas;
            set
            {
                _ErrorCodeDatas = value;
                OnPropertyChanged(nameof(ErrorCodeDatas));
            }
        }

        public ErrorCodeModel SelectedErrorCodePreview
        {
            get => _SelectedErrorCodePreview;
            set
            {
                _SelectedErrorCodePreview = value;
                OnPropertyChanged(nameof(SelectedErrorCodePreview));
            }
        }

        public bool IsErrorCheckByPass
        {
            get => _IsErrorCheckByPass;
            set
            {
                if (_IsErrorCheckByPass != value)
                {
                    _IsErrorCheckByPass = value;
                    OnPropertyChanged(nameof(IsErrorCheckByPass));
                }
            }
        }

        public bool IsDoorCheckByPass
        {
            get => _IsDoorCheckByPass;
            set
            {
                if (_IsDoorCheckByPass != value)
                {
                    _IsDoorCheckByPass = value;
                    OnPropertyChanged(nameof(IsDoorCheckByPass));
                }
            }
        }

        public bool IsBuzzer
        {
            get => _IsBuzzer;
            set
            {
                if (_IsBuzzer != value)
                {
                    _IsBuzzer = value;
                    OnPropertyChanged(nameof(IsBuzzer));
                    _Messenger?.Send(new LogMessage(ModelName, LogLevel.Warning, "SetIO", $"三色燈BZ:{value}"));
                }
            }
        }

        public int ButtonType
        {
            get => _ButtonType;
            set
            {
                _ButtonType = value;
                OnPropertyChanged(nameof(ButtonType));
                switch (_ButtonType)
                {
                    case 0:
                    default: // OK
                        UseOKButton = true;
                        UseCancelButton = false;
                        break;
                    case 1: // OK Cancel
                        UseOKButton = true;
                        UseCancelButton = true;
                        break;
                }
            }
        }
        public bool UseCancelButton
        {
            get => _UseCancelButton;
            set
            {
                _UseCancelButton = value;
                OnPropertyChanged(nameof(UseCancelButton));
            }
        }
        public bool UseOKButton
        {
            get => _UseOKButton;
            set
            {
                _UseOKButton = value;
                OnPropertyChanged(nameof(UseOKButton));
            }
        }

        public int Top
        {
            get => _Top;
            set
            {
                _Top = value;
                OnPropertyChanged(nameof(Top));
            }
        }

        public int Left
        {
            get => _Left;
            set
            {
                _Left = value;
                OnPropertyChanged(nameof(Left));
            }
        }

        public string AlertMessage
        {
            get => _AlertMessage;
            set
            {
                _AlertMessage = value;
                OnPropertyChanged(nameof(AlertMessage));
            }
        }

        public bool IsOKPressed
        {
            get => _IsOKPressed;
            set
            {
                _IsOKPressed = value;
                OnPropertyChanged();
            }
        }

        public void AddErrorCode(ErrorCodeModel errorCodeModel)
        {
            if (ErrorCodeDatas.Select(x => x.Code).Contains(errorCodeModel.Code))
            {
                return;
            }
            ErrorCodeDatas.Add(errorCodeModel);
            OnPropertyChanged(nameof(ErrorCodeDatas));
        }

        public void RemoveErrorCode(int code)
        {
            var itemToRemove = ErrorCodeDatas.FirstOrDefault(x => x.Code == code);
            if (itemToRemove != null)
            {
                ErrorCodeDatas.Remove(itemToRemove);
                OnPropertyChanged(nameof(ErrorCodeDatas));
            }
        }

        #endregion

        #region Commands

        public RelayCommand CloseWindowCommand { get; private set; }
        public RelayCommand HOMECommand { get; private set; }
        public RelayCommand EnableAxesCommand { get; private set; }

        #endregion
    }

    public class ErrorCodeModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "ErrorCodeModel";
        private int _Code = 0;
        private string _Level = string.Empty;
        private string _Source = string.Empty;
        private string _Description = string.Empty;

        public int Code
        {
            get => _Code;
            set
            {
                _Code = value;
                OnPropertyChanged(nameof(Code));
            }
        }
        public string Level
        {
            get => _Level;
            set
            {
                _Level = value;
                OnPropertyChanged(nameof(Level));
            }
        }
        public string Source
        {
            get => _Source;
            set
            {
                _Source = value;
                OnPropertyChanged(nameof(Source));
            }
        }
        public string Description
        {
            get => _Description;
            set
            {
                _Description = value;
                OnPropertyChanged(nameof(Description));
            }
        }

        public ErrorCodeModel() { }
        public ErrorCodeModel(int code, string level, string source, string description)
        {
            Code = code;
            Level = level;
            Source = source;
            Description = description;
        }
        public ErrorCodeModel(ErrorListModel errorListModel)
        {
            Code = errorListModel.Code;
            Level = errorListModel.Level;
            Source = errorListModel.Type;
            Description = errorListModel.Descriptions;
        }
    }
}
