using CommunityToolkit.Mvvm.Messaging;
using System;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    public class StatusAlertWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "StatusAlertWindowViewModel";
        private readonly IMessenger _Messenger;
        public StatusAlertWindowViewModel(IMessenger messenger)
        {
            _Messenger = messenger;

            CloseWindowCommand = new RelayCommand(_ =>
            {
                CloseWindow?.Invoke();
            });

            OKCommand = new RelayCommand(_ =>
            {
                IsOKPressed = true;
                RequestClose?.Invoke(true);
            });

            CancelCommand = new RelayCommand(_ =>
            {
                RequestClose?.Invoke(false);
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

        #endregion

        #region Properties

        public int ButtonType
        {
            get => _ButtonType;
            set
            {
                _ButtonType = value;
                OnPropertyChanged(nameof(ButtonType));
                switch (_ButtonType)
                {
                    case 0: default: // OK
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

        #endregion

        #region Commands

        public RelayCommand CloseWindowCommand { get; private set; }
        public RelayCommand OKCommand { get; private set; }
        public RelayCommand CancelCommand { get; private set; }

        #endregion
    }
}
