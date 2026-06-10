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
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            // 印出完整例外資訊
            MessageBox.Show(
                $"Unhandled Exception: {e.Exception.Message}\n\n{e.Exception.StackTrace}",
                "Unhandled Exception",
                MessageBoxButton.OK, MessageBoxImage.Error);

            // 你也可以在這裡中斷偵錯
            System.Diagnostics.Debugger.Break();
            e.Handled = false; // 或 true 讓程式繼續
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

            // 2. 顯示登入視窗
            var loginWindow = new LoginWindowView(vm.LoginWindowVM);
            bool? loginResult = loginWindow.ShowDialog();

            if (loginResult != true)
            {
                Shutdown();
                return;
            }

            // 3. 顯示初始化讀條 / 轉圈視窗
            var progressWindow = default(StartupProgressWindow);

            // 4. Admin 顯示啟動選項；OP / Eng 直接預設啟動
            if (vm.UserMode == 0)
            {
                // Admin：可編輯、可儲存、不要求既有 StartupFeatureSelection.ini
                vm.IsStartupOptionEditable = true;
                vm.IsStartupOptionSaveEnabled = true;
                vm.IsStartupSelectionFileRequired = false;

                vm.LoadStartupFeatureOptions(applySavedSelection: true);

                var optionWindow = new AdminStartupOptionWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                bool? optionResult = optionWindow.ShowDialog();

                if (optionResult != true)
                {
                    Shutdown();
                    return;
                }

                progressWindow = new StartupProgressWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                progressWindow.Show();

                await vm.InitializeAfterLoginAsync(vm.StartupFeatureOptions);
            }
            else if (vm.UserMode == 1)
            {
                // ENG：可編輯、不可儲存、必須已有 Admin 儲存檔
                vm.IsStartupOptionEditable = true;
                vm.IsStartupOptionSaveEnabled = false;
                vm.IsStartupSelectionFileRequired = true;

                vm.LoadStartupFeatureOptions(applySavedSelection: true);

                var optionWindow = new AdminStartupOptionWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                bool? optionResult = optionWindow.ShowDialog();

                if (optionResult != true)
                {
                    Shutdown();
                    return;
                }

                progressWindow = new StartupProgressWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                progressWindow.Show();

                await vm.InitializeAfterLoginAsync(vm.StartupFeatureOptions);
            }
            else if (vm.UserMode == 2)
            {
                // OP：不可編輯、不可儲存、必須已有 Admin 儲存檔
                vm.IsStartupOptionEditable = false;
                vm.IsStartupOptionSaveEnabled = false;
                vm.IsStartupSelectionFileRequired = true;

                vm.LoadStartupFeatureOptions(applySavedSelection: true);

                var optionWindow = new AdminStartupOptionWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                bool? optionResult = optionWindow.ShowDialog();

                if (optionResult != true)
                {
                    Shutdown();
                    return;
                }

                progressWindow = new StartupProgressWindow(vm)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };

                progressWindow.Show();

                await vm.InitializeAfterLoginAsync(vm.StartupFeatureOptions);
            }

            progressWindow.Close();

            // 5. 顯示主視窗
            var shell = new MainWindow();

            shell.DataContext = vm;

            MainWindow = shell;
            ShutdownMode = ShutdownMode.OnMainWindowClose;

            shell.Show();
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
