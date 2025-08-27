using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Interop;
using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperBIN.Event;
using SimpleSuperBIN.Model;
using SimpleSuperBIN.ViewModel;
using Win_SuperBBase_DLL.Model;

namespace SimpleSuperBIN
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window, IRecipient<string>, IRecipient<IOMessage>, IRecipient<LogMessage>
    {
        private readonly IMessenger _messenger;
        public ObservableCollection<string> LogMessages { get; private set; }

        public MainWindow()
        {
            InitializeComponent();
            LogMessages = new ObservableCollection<string>();
            _messenger = WeakReferenceMessenger.Default;
            _messenger.Register<string>(this);
            _messenger.Register<IOMessage>(this);
            _messenger.Register<LogMessage>(this);
            this.DataContext = new MainWindowViewModel(_messenger);
            ctrlJog.SetMessenger(_messenger);
            ctrlStep.SetMessenger(_messenger);
            laserItems.SetMessenger(_messenger);
        }

        public void UnregisterMessages()
        {
            _messenger.UnregisterAll(this); // 取消此接收者的所有訊息註冊
            // 或者 _messenger.Unregister<LogMessage>(this); 只取消特定類型
            Console.WriteLine("ReceiverViewModel: Unregistered all messages.");
        }

        // (可選) 處理 Lambda 回呼的方式
        // private void HandleLogMessage(string message)
        // {
        //     Application.Current.Dispatcher.Invoke(() =>
        //     {
        //         string logEntry = $"{DateTime.Now:yyyy/MM/dd HH:mm:ss.f} - ViewLog (Lambda): {message}";
        //         LogMessages.Add(logEntry);
        //         System.Diagnostics.Debug.WriteLine(logEntry);
        //     });
        // }

        public void Receive(string message)
        {
            SetLog($"[{DateTime.Now:yyyy/MM/dd HH:mm:ss.f}]{message}");
        }

        public void Receive(IOMessage iOMessage)
        {
            var ioEventData = iOMessage._iOControlEventData;
            SetLog($"[{DateTime.Now:yyyy/MM/dd HH:mm:ss.f}]({ioEventData.Port}, {ioEventData.Bit})={ioEventData.Status}");
        }

        public void Receive(LogMessage logMessage)
        {
            var logEventData = logMessage;
            SetLog($"[{DateTime.Now:yyyy/MM/dd HH:mm:ss.f}][{logEventData.ClassName}][{logEventData.FuncionName}]{logEventData.Text}");
        }

        private void SetLog(string logEntry)
        {
            // 當從 ViewModel 收到 string 類型的訊息時，此方法會被呼叫
            // 確保在 UI 執行緒上更新 LogMessages (如果它繫結到 UI，
            // 但 List<string> 本身不直接支援 UI 更新通知，除非您手動刷新或用 ObservableCollection)
            // 由於 Messenger 的回呼通常在發送者的執行緒上執行，
            // 如果發送者在 UI 執行緒，這裡也是 UI 執行緒。
            // 如果發送者可能在背景執行緒，您需要 Dispatcher.Invoke。
            // CommunityToolkit.Mvvm 的 Messenger 通常會嘗試在註冊者的同步上下文 (SynchronizationContext) 上回呼，
            // 對於 WPF UI 元素，這通常是 UI 執行緒。

            Application.Current.Dispatcher.Invoke(() => // 確保在 UI 執行緒操作
            {
                // 如果您想在 UI 上顯示這些 Log，您需要將它們繫結到一個 ItemsControl
                // 並且 LogMessages 應該是 ObservableCollection<string> 才能自動更新 UI
                // 例如，如果您有一個 ListBox 名為 LogListBox：
                // LogListBox.Items.Insert(0, logEntry); // 在頂部插入
                try
                {
                    listBox_EngineerLog.Items.Insert(0, logEntry);
                    if (listBox_EngineerLog.Items.Count > 100)
                    {
                        listBox_EngineerLog.Items.RemoveAt(100);
                    }
                    System.Diagnostics.Debug.WriteLine(logEntry); // 在偵錯輸出中查看
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error on OnEventTrigger: " + ex.ToString());
                }
            });
        }
    }
}