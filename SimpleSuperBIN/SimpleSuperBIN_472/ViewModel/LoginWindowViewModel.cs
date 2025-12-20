using System;
using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_DLL.Enum;
using SimpleSuperbIN_472.Event;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472.ViewModel
{
    public class LoginWindowMessage
    {
        public AuthEnum _AuthEnum { get; }
        public string _Action { get; }
        public string _Message { get; }
        public DateTime Timestamp { get; }

        public LoginWindowMessage(AuthEnum authEnum, string action, string message = "")
        {
            _AuthEnum = authEnum;
            _Action = action;
            _Message = message;
            Timestamp = DateTime.Now;
        }
    }

    public class LoginWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "LoginWindowViewModel";
        public LoginWindowViewModel() { }
        public LoginWindowViewModel(IMessenger messenger)
        {
            _messenger = messenger;
            _messenger.Send($"LoginWindowViewModel");
        }

        #region Fields

        private readonly IMessenger _messenger;
        private AuthEnum _authEnum = AuthEnum.Operator;
        private string _AccountInput = "";
        private string _PasswordInput = "";

        #endregion

        #region Properties

        public AuthEnum Author { get => _authEnum; set { _authEnum = value; OnPropertyChanged(nameof(Author)); } }
        public string AccountInput { get => _AccountInput; set { _AccountInput = value; OnPropertyChanged(nameof(AccountInput)); } }
        public string PasswordInput { get => _PasswordInput; set { _PasswordInput = value; OnPropertyChanged(nameof(PasswordInput)); } }

        #endregion

        #region Command

        private RelayCommand _LoginCommand;
        public RelayCommand LoginCommand
        {
            get
            {
                return _LoginCommand ?? (_LoginCommand = new RelayCommand(o =>
                {
                    Author = AuthEnum.Engineer;
                    _messenger?.Send(new LogMessage("Login", LogLevel.Info, "LoginCommand", $"登入成功，當前層級為{Author.ToString()}"));
                    _messenger?.Send(new LoginWindowMessage(Author, "Close", "LoginCommand"));
                }, o => true));
            }
        }

        private RelayCommand _LogoutCommand;
        public RelayCommand LogoutCommand
        {
            get
            {
                return _LogoutCommand ?? (_LogoutCommand = new RelayCommand(o =>
                {
                    Author = AuthEnum.Operator;
                    _messenger?.Send(new LogMessage("Login", LogLevel.Info, "LogoutCommand", $"登出成功，當前層級為{Author.ToString()}"));
                    _messenger?.Send(new LoginWindowMessage(Author, "Close", "LogoutCommand"));
                }, o => true));
            }
        }

        private RelayCommand _EditCommand;
        public RelayCommand EditCommand
        {
            get
            {
                return _EditCommand ?? (_EditCommand = new RelayCommand(o =>
                {
                    Author = AuthEnum.Admin;
                    _messenger?.Send(new LogMessage("Login", LogLevel.Info, "EditCommand", $"權限資料已修改{Author.ToString()}"));
                }, o => true));
            }
        }

        private RelayCommand _CancelCommand;
        public RelayCommand CancelCommand
        {
            get
            {
                return _CancelCommand ?? (_CancelCommand = new RelayCommand(o =>
                {
                    _messenger?.Send(new LogMessage("Login", LogLevel.Info, "_CancelCommand", $"登入取消，當前層級為{Author.ToString()}"));
                    _messenger?.Send(new LoginWindowMessage(Author, "Close", "CancelCommand"));
                }, o => true));
            }
        }

        #endregion
    }
}
