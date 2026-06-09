using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_DLL.Enum;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    #region Message

    /// <summary>
    /// Login / Logout 事件訊息，透過 IMessenger 廣播給 MainWindowViewModel。
    /// Action:
    ///   "Login"       — 登入成功，_AuthEnum = 對應角色
    ///   "LoginFailed" — 帳密錯誤，_AuthEnum = Operator
    ///   "Logout"      — 登出，    _AuthEnum = Operator
    ///   "Cancel"      — 使用者取消，維持現有狀態（不改變 Author）
    /// </summary>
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

    #endregion

    public class LoginWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "LoginWindowViewModel";

        public LoginWindowViewModel() { }
        public LoginWindowViewModel(IMessenger messenger)
        {
            _Messenger = messenger;
        }

        #region Fields

        private readonly IMessenger _Messenger;

        private AuthEnum _authEnum = AuthEnum.Operator;
        private string _AccountInput = "";
        private string _PasswordInput = "";
        private string _LoginMessage = "";
        private bool _IsLoginPanelVisible = false; 
        public event Action<bool?> CloseWindow;
        public event Action ClearPassword;

        private bool _IsAuthenticated = false;

        // AccountDatas 由 MainWindowViewModel 注入（或透過 Register 傳入）
        private ObservableCollection<AccountModel> _AccountDatas
            = new ObservableCollection<AccountModel>();

        #endregion

        #region Properties

        /// <summary>目前登入角色（Operator / Engineer / Admin）</summary>
        public AuthEnum Author 
        { 
            get => _authEnum; 
            set 
            { 
                SetProperty(ref _authEnum, value);
                OnPropertyChanged(nameof(Author));
                OnPropertyChanged(nameof(AuthorDisplayName));
                OnPropertyChanged(nameof(IsLoggedIn));
                OnPropertyChanged(nameof(IsLoginButtonVisible));
            } 
        }

        /// <summary>顯示用角色名稱</summary>
        public string AuthorDisplayName
        {
            get
            {
                switch (Author)
                {
                    case AuthEnum.Admin: return "Admin";
                    case AuthEnum.Engineer: return "Engineer";
                    default: return "Operator";
                }
            }
        }

        public bool IsAuthenticated
        {
            get => _IsAuthenticated;
            set
            {
                SetProperty(ref _IsAuthenticated, value);
                OnPropertyChanged(nameof(IsAuthenticated));
                OnPropertyChanged(nameof(IsLoggedIn));
                OnPropertyChanged(nameof(IsLoginButtonVisible));
            }
        }

        /// <summary>是否已登入（非 Operator 就算登入）</summary>
        public bool IsLoggedIn => IsAuthenticated;
        public bool IsLoginButtonVisible => !IsAuthenticated;

        public string AccountInput 
        {
            get => _AccountInput;
            set 
            { 
                SetProperty(ref _AccountInput, value);
                OnPropertyChanged(nameof(AccountInput));
            } 
        }

        /// <summary>密碼輸入（ViewModel 層保持 string；View 層 PasswordBox 透過 code-behind 注入）</summary>
        public string PasswordInput 
        {
            get => _PasswordInput; 
            set 
            { 
                SetProperty(ref _PasswordInput, value);
                OnPropertyChanged(nameof(PasswordInput));
            }
        }

        /// <summary>登入結果訊息（顯示在 UI 的提示文字）</summary>
        public string LoginMessage
        {
            get => _LoginMessage;
            set 
            { 
                SetProperty(ref _LoginMessage, value);
                OnPropertyChanged(nameof(LoginMessage));
            }
        }

        /// <summary>控制登入面板的展開/收合（嵌入式 UI 用）</summary>
        public bool IsLoginPanelVisible
        {
            get => _IsLoginPanelVisible;
            set 
            { 
                SetProperty(ref _IsLoginPanelVisible, value);
                OnPropertyChanged(nameof(IsLoginPanelVisible)); 
            }
        }

        /// <summary>
        /// 由 MainWindowViewModel 注入的帳號清單。
        /// 設定後會觸發 CanExecute 更新。
        /// </summary>
        public ObservableCollection<AccountModel> AccountDatas
        {
            get => _AccountDatas;
            set
            {
                _AccountDatas = value ?? new ObservableCollection<AccountModel>();
                OnPropertyChanged(nameof(AccountDatas));
            }
        }

        #endregion

        #region Command

        private RelayCommand _ToggleLoginPanelCommand;
        /// <summary>展開 / 收合登入面板</summary>
        public RelayCommand ToggleLoginPanelCommand =>
            _ToggleLoginPanelCommand ?? (_ToggleLoginPanelCommand = new RelayCommand(
                o =>
                {
                    IsLoginPanelVisible = !IsLoginPanelVisible;
                    if (!IsLoginPanelVisible)
                    {
                        // 收合時清空輸入
                        AccountInput = "";
                        PasswordInput = "";
                        LoginMessage = ""; 
                        ClearPassword?.Invoke();
                    }
                },
                o => true));

        private RelayCommand _LoginCommand;
        /// <summary>
        /// 登入：比對 AccountDatas；
        ///   成功 → Author = UserLevel 對應的 AuthEnum，Send LoginWindowMessage("Login")
        ///   失敗 → Author = Operator，              Send LoginWindowMessage("LoginFailed")
        /// </summary>
        public RelayCommand LoginCommand
        {
            get
            {
                return _LoginCommand ?? (_LoginCommand = new RelayCommand(
                    o =>
                    {
                        var matched = AccountDatas.FirstOrDefault(a =>
                            string.Equals(a.Account, AccountInput, StringComparison.Ordinal) &&
                            string.Equals(a.Password, PasswordInput, StringComparison.Ordinal));

                        if (matched != null)
                        {
                            // 解析 UserLevel → AuthEnum
                            AuthEnum resolvedAuth = ParseUserLevel(matched.UserLevel);
                            Author = resolvedAuth;
                            IsAuthenticated = true;
                            LoginMessage = $"✅ 登入成功  [{AuthorDisplayName}]";

                            _Messenger?.Send(new LogMessage(
                                "Login", LogLevel.Info, "LoginCommand",
                                $"帳號 [{matched.Account}] 登入成功，層級 = {Author}"));

                            _Messenger?.Send(new LoginWindowMessage(
                                Author, "Login", $"Account:{matched.Account}"));

                            // 登入成功後收合面板
                            AccountInput = "";
                            PasswordInput = "";
                            LoginMessage = "";
                            ClearPassword?.Invoke();
                            CloseWindow?.Invoke(true);
                        }
                        else
                        {
                            // 帳密錯誤 → 強制 Operator
                            Author = AuthEnum.Operator;
                            IsAuthenticated = false;
                            LoginMessage = "❌ 帳號或密碼錯誤，已切換至 Operator 模式";

                            var logMessage = new LogMessage(
                                "Login", LogLevel.Warning, "LoginCommand",
                                $"帳號 [{AccountInput}] 登入失敗");
                            _Messenger?.Send(logMessage);

                            _Messenger?.Send(new LoginWindowMessage(
                                AuthEnum.Operator, "LoginFailed", $"Account:{AccountInput}"));

                            PasswordInput = "";
                            ClearPassword?.Invoke();
                        }
                    }, o => true));
            }
        }

        private RelayCommand _LogoutCommand;
        /// <summary>登出：Author → Operator，Send LoginWindowMessage("Logout")</summary>
        public RelayCommand LogoutCommand
        {
            get
            {
                return _LogoutCommand ?? (_LogoutCommand = new RelayCommand(
                    o =>
                    {
                        string prevAccount = AccountInput;
                        Author = AuthEnum.Operator;
                        IsAuthenticated = false;
                        LoginMessage = "👋 已登出，切換至 Operator 模式";
                        AccountInput = "";
                        PasswordInput = "";
                        ClearPassword?.Invoke();

                        _Messenger?.Send(new LogMessage(
                            "Login", LogLevel.Info, "LogoutCommand",
                            $"登出成功，層級 = {Author}"));

                        _Messenger?.Send(new LoginWindowMessage(
                            AuthEnum.Operator, "Logout", "LogoutCommand"));
                    }, o => IsLoggedIn));
            }
        }

        private RelayCommand _CancelCommand;
        /// <summary>取消：收合面板，不改變 Author</summary>
        public RelayCommand CancelCommand =>
            _CancelCommand ?? (_CancelCommand = new RelayCommand(
                o =>
                {
                    Author = AuthEnum.Operator;
                    IsAuthenticated = true;

                    IsLoginPanelVisible = false;
                    AccountInput = "";
                    PasswordInput = "";
                    LoginMessage = "以 Operator 預設登入";
                    ClearPassword?.Invoke();

                    _Messenger?.Send(new LogMessage(
                        "Login",
                        LogLevel.Info,
                        "CancelCommand",
                        "使用者取消帳密登入，改以 Operator 預設登入"));

                    // 重點：送 Login，而不是 Cancel，讓 MainWindowViewModel 明確 UserMode = 2。
                    _Messenger?.Send(new LoginWindowMessage(
                        AuthEnum.Operator,
                        "Login",
                        "Default Operator login"));

                    CloseWindow?.Invoke(true);
                }, o => true));

        #endregion

        #region Helpers

        /// <summary>
        /// 解析 AccountModel.UserLevel 字串為 AuthEnum。
        /// </summary>
        /// <param name="userLevel"></param>
        /// <returns>
        /// "0", "ADM", "ADMIN" → Admin
        /// "1", "ENG", "ENGINEER" → Engineer
        /// "2", "OP", "OPERATOR" 或其他 → Operator
        /// </returns>
        private static AuthEnum ParseUserLevel(string userLevel)
        {
            string level = userLevel?.Trim() ?? string.Empty;

            switch (level.ToUpperInvariant())
            {
                case "0":
                case "ADM":
                case "ADMIN":
                    return AuthEnum.Admin;

                case "1":
                case "ENG":
                case "ENGINEER":
                    return AuthEnum.Engineer;

                case "2":
                case "OP":
                case "OPERATOR":
                default:
                    return AuthEnum.Operator;
            }
        }

        #endregion
    }
}
