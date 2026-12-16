using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using SimpleSuperbIN_472.Configuration;
using SimpleSuperbIN_472.Data;
using SimpleSuperbIN_472.FlowControl;
using SimpleSuperbIN_472.Recipes;
using SimpleSuperbIN_472.View;
using SimpleSuperbIN_472.ViewModel;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperbIN_472
{
    /// <summary>
    /// App.xaml 的互動邏輯
    /// </summary>
    public partial class App : Application
    {
        private IServiceProvider _serviceProvider;

        public App()
        {
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;

            // 背景執行緒（Thread / ThreadPool）未處理例外
            AppDomain.CurrentDomain.UnhandledException += App_AppDomainUnhandledException;

            // Task 例外未 Observe（未 await / 未 Wait）
            TaskScheduler.UnobservedTaskException += App_UnobservedTaskException;
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            // 先落盤，再顯示訊息框
            Model.CrashLog.Write("Dispatcher", e.Exception);

            MessageBox.Show(
                $"Unhandled Exception: {e.Exception.Message}\n\n{e.Exception.StackTrace}",
                "Unhandled Exception",
                MessageBoxButton.OK, MessageBoxImage.Error);

            // 你也可以在這裡中斷偵錯
            System.Diagnostics.Debugger.Break();
            e.Handled = false; // 或 true 讓程式繼續
        }

        private void App_AppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            // 非 UI 執行緒的未處理例外；此事件後程式通常會結束，僅能記錄
            Model.CrashLog.Write("AppDomain", e.ExceptionObject);
        }

        private void App_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            Model.CrashLog.Write("UnobservedTask", e.Exception);

            // 標記已觀察，避免 Finalizer 執行緒之後再使程式崩潰
            e.SetObserved();
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 啟動流程中會依序關閉 LoginWindow / AdminStartupOptionWindow。
            // 若維持預設 OnLastWindowClose，LoginWindow 一關閉 App 就會開始 Shutdown。
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var services = new ServiceCollection();
            RegisterInfrastructure(services);
            RegisterHardwareServices(services);
            RegisterViewModels(services);

            _serviceProvider = services.BuildServiceProvider();

            var vm = _serviceProvider.GetRequiredService<ViewModel.MainWindowViewModel>();

            // 1. 只載入 DB 與帳號資料
            await vm.InitializeForLoginAsync();
            vm.LoginWindowVM.IsLoginPanelVisible = true;

            bool restartLogin = true;
            while (restartLogin)
            {
                restartLogin = false;

                // ===== 1. Login =====
                var loginWindow = new LoginWindowView(vm.LoginWindowVM);
                bool? loginResult = loginWindow.ShowDialog();

                if (loginResult != true)
                {
                    Shutdown();
                    return;
                }

                // ===== 2. Role 設定 =====
                if (vm.UserMode == 0)
                {
                    vm.IsStartupOptionEditable = true;
                    vm.IsStartupOptionSaveEnabled = true;
                    vm.IsStartupSelectionFileRequired = false;
                }
                else if (vm.UserMode == 1)
                {
                    vm.IsStartupOptionEditable = true;
                    vm.IsStartupOptionSaveEnabled = false;
                    vm.IsStartupSelectionFileRequired = true;
                }
                else if (vm.UserMode == 2)
                {
                    vm.IsStartupOptionEditable = false;
                    vm.IsStartupOptionSaveEnabled = false;
                    vm.IsStartupSelectionFileRequired = true;
                }

                vm.LoadStartupFeatureOptions(true);

                // ===== 3. AdminOption =====
                var optionWindow = new AdminStartupOptionWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                bool? optionResult = optionWindow.ShowDialog();

                if (optionWindow.ShouldShutdownApplication)
                {
                    Shutdown();
                    return;
                }

                if (optionResult != true)
                {
                    restartLogin = true;
                    continue;
                }

                // ===== 4. 初始化 =====
                var progressWindow = new StartupProgressWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                progressWindow.Show();
                await vm.InitializeAfterLoginAsync(vm.StartupFeatureOptions);
                progressWindow.Close();

                // ===== 5. MainWindow =====
                var shell = new MainWindow
                {
                    DataContext = vm
                };

                MainWindow = shell;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                shell.Show();
            }
        }

        private static void RegisterInfrastructure(IServiceCollection services)
        {
            services.AddSingleton<IMessenger>(_ => WeakReferenceMessenger.Default);
            services.AddSingleton<IAppConfiguration, IniAppConfiguration>();
            services.AddSingleton<LogMessageControlModel>();

            // SQLite Repository：唯一知道 DatabasePath 的地方
            services.AddSingleton<ISQLiteRepository>(sp =>
            {
                var config = sp.GetRequiredService<IAppConfiguration>();
                var messenger = sp.GetRequiredService<IMessenger>();
                return new SQLiteRepository(config.DatabasePath, messenger);
            });
        }

        private static void RegisterHardwareServices(IServiceCollection services)
        {
            // FlowControl 排程器
            services.AddSingleton<TaskFlowControl>(sp =>
                new TaskFlowControl(sp.GetRequiredService<IMessenger>()));

            // Recipe 引擎
            services.AddSingleton<RecipeFactory>();
            services.AddSingleton<RecipeManagerService>();
        }

        private static void RegisterViewModels(IServiceCollection services)
        {
            // 主 ViewModel（God Object 拆解後仍是 Singleton）
            services.AddSingleton<ViewModel.MainWindowViewModel>(sp => new ViewModel.MainWindowViewModel(
                sp.GetRequiredService<IMessenger>(),
                sp.GetRequiredService<LogMessageControlModel>(),
                sp.GetRequiredService<IAppConfiguration>(),
                sp.GetRequiredService<TaskFlowControl>(),
                sp.GetRequiredService<RecipeManagerService>(),
                sp.GetRequiredService<ISQLiteRepository>()));
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // 釋放實作 IDisposable 的 Singleton
            (_serviceProvider as IDisposable)?.Dispose();
            base.OnExit(e);
        }
    }
}
