using System;
using System.Windows.Media;
using System.Windows.Threading;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperBIN_472.ViewModel.ControlModel
{
    public partial class ClockControlModel : NotifyObjectBase, IDisposable
    {
        private int _ShowFormat = 0;
        public int ShowFormat
        {
            get => _ShowFormat;
            set
            {
                if (_ShowFormat != value)
                {
                    _ShowFormat = value;
                    OnPropertyChanged(nameof(ShowFormat));
                }
            }
        }

        private string _currentTime;
        public string CurrentTime
        {
            get => _currentTime;
            set 
            {
                if (_currentTime != value)
                {
                    _currentTime = value; 
                    OnPropertyChanged(nameof(CurrentTime));
                } 
            }
        }

        public ClockControlModel()
        {
            UpdateTime();
        }

        public void Initial()
        {
            CompositionTarget.Rendering += OnRendering;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            UpdateTime();
        }

        private void UpdateTime()
        {
            if (ShowFormat == 0)
                CurrentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            else if (ShowFormat == 1) 
                CurrentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.f", System.Globalization.CultureInfo.InvariantCulture);
        }

        // (可選) 如果這個 UserControl 可能被移除，考慮釋放計時器
        public void StopTimer()
        {
            CompositionTarget.Rendering -= OnRendering;
        }

        public override string ModelName { get; set; } = "ClockControlModel";

        private bool _disposed = false;

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    StopTimer();
                }
                _disposed = true;
                base.Dispose(disposing);
            }
        }
    }
}
