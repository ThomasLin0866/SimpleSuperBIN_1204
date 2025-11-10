using System.Windows;

namespace SimpleSuperBIN_472
{
    /// <summary>
    /// App.xaml 的互動邏輯
    /// </summary>
    public partial class App : Application
    {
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
    }
}
