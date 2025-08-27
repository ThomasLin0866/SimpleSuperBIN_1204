using System;
using System.Windows.Threading;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperBIN_472.ViewModel.ControlModel
{
    public partial class ClockControlModel : NotifyObjectBase, IDisposable
    {
        private string _currentTime;
        public string CurrentTime
        {
            get => _currentTime;
            set { _currentTime = value; OnPropertyChanged(nameof(CurrentTime)); }
        }

        private DispatcherTimer _timer;

        public ClockControlModel()
        {
            // 初始化計時器
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100) // 每 100 毫秒更新一次，以顯示 .s (十分之一秒)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();

            // 初始化時間
            UpdateTime();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            UpdateTime();
        }

        private void UpdateTime()
        {
            // 格式化時間字串：yyyy/MM/dd hh:mm:ss.s
            // hh: 12小時制 (01-12)
            // mm: 分鐘
            // ss: 秒
            // .s: 十分之一秒 (注意 .f 是百分之一秒，.ff 是千分之一秒，.s 不是標準 .NET 格式，我們需要用 .f)
            // 要顯示到十分之一秒，標準格式是 .f
            // 如果堅持 .s 的字面格式，可能需要手動處理或找到特定文化特性
            // 我們這裡使用 .f 代表十分之一秒
            CurrentTime = DateTime.Now.ToString("yyyy/MM/dd hh:mm:ss.f", System.Globalization.CultureInfo.InvariantCulture);
        }

        // (可選) 如果這個 UserControl 可能被移除，考慮釋放計時器
        public void StopTimer()
        {
            if (_timer != null)
            {
                _timer.Tick -= Timer_Tick;
                _timer.Stop();
                _timer = null;
            }
        }

        public override string ModelName { get; set; } = "ClockControlModel";

        private bool _disposed = false;

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // 釋放受控資源 (例如停止計時器)
                    StopTimer();
                }
                // 釋放非受控資源 (如果有的話)
                _disposed = true;
                base.Dispose(disposing);
            }
        }
    }
}
