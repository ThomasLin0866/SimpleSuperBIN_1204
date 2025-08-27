using ACS.SPiiPlusNET;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperBIN.Model.ACS
{
    public class AxisDrive : NotifyObjectBase
    {
        #region Fields
        private bool _isAxesConnected;
        private bool _isAxesMoving = false;
        private double _axesIncrement;
        private double _axesFeedbackPosition;
        private Axis _axisChannel;
        #endregion

        public AxisDrive(Axis axisChannel)
        {
            _axisChannel = axisChannel;
            Init();
        }

        #region Initialize

        private void Init()
        {
            AxesIncrement = 1000;
            AxesFeedbackPosition = 0;
        }

        #endregion

        #region Properties

        public override string ModelName { get; set; } = "AxisDrive";

        public Axis AxisChannel => _axisChannel;

        public int AxisChannelNumber => (int) _axisChannel;

        public bool IsAxesConnected
        {
            get => _isAxesConnected;
            set
            {
                if (_isAxesConnected == value) return;

                _isAxesConnected = value;

                OnPropertyChanged(nameof(IsAxesConnected));
            }
        }

        public bool IsAxesMoving
        {
            get => _isAxesMoving;
            set
            {
                if (_isAxesMoving == value) return;

                _isAxesMoving = value;

                if (_isAxesMoving)
                {

                }

                OnPropertyChanged(nameof(IsAxesMoving));
            }
        }

        public double AxesIncrement
        {
            get { return _axesIncrement; }
            set
            {
                if (_axesIncrement == value) return;

                _axesIncrement = value;

                OnPropertyChanged(nameof(AxesIncrement));
            }
        }

        public double AxesFeedbackPosition
        {
            get { return _axesFeedbackPosition; }
            set
            {
                if (_axesFeedbackPosition == value) return;

                _axesFeedbackPosition = value;

                OnPropertyChanged(nameof(AxesFeedbackPosition));
            }
        }

        #endregion

        private bool _disposed = false;

        protected void Dispose(bool disposing) // 覆寫基底類別的 abstract 方法
        {
            if (disposing)
            {
            }
            base.Dispose(disposing);
        }
    }
}