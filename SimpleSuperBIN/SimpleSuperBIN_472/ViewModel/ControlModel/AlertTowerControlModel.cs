using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Threading;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel.ControlModel
{
    public enum TowerLightState
    {
        Off = 0,
        On = 1,
        Blink = 2,
        Toal = 3
    }

    public class AlertTowerState
    {
        public TowerLightState Red { get; set; } = TowerLightState.Off;
        public TowerLightState Yellow { get; set; } = TowerLightState.Off;
        public TowerLightState Green { get; set; } = TowerLightState.Off;
    }

    public class EnumToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null) return false;
            return value.ToString() == parameter.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if ((bool)value && parameter != null)
                return System.Enum.Parse(targetType, parameter.ToString());
            return Binding.DoNothing;
        }
    }

    public class AlertTowerControlModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "AlertTowerControlModel";
        public AlertTowerControlModel(IMessenger messenger)
        {
            _Messenger = messenger;
            for (int i = 0; i < 8; i++)
            {
                TowerStates.Add(i, new AlertTowerState
                {
                    Red = (i & 4) != 0 ? TowerLightState.On : TowerLightState.Off,
                    Yellow = (i & 2) != 0 ? TowerLightState.On : TowerLightState.Off,
                    Green = (i & 1) != 0 ? TowerLightState.On : TowerLightState.Off
                });
            }
        }

        #region Fields

        private readonly IMessenger _Messenger;

        #endregion

        public Dictionary<int, AlertTowerState> TowerStates { get; set; } = new Dictionary<int, AlertTowerState>();
        public int StateCode
        {
            get => (IsRedLightOn ? 4 : 0) | (IsYellowLightOn ? 2 : 0) | (IsGreenLightOn ? 1 : 0);
            set
            {
                IsRedLightOn = (value & 4) != 0;
                IsYellowLightOn = (value & 2) != 0;
                IsGreenLightOn = (value & 1) != 0;
            }
        }

        // 例如：取得第1組燈的狀態
        public AlertTowerState CurrentState
        {
            get => TowerStates.ContainsKey(1) ? TowerStates[1] : null;
            set { TowerStates[1] = value; OnPropertyChanged(nameof(CurrentState)); }
        }

        private TowerLightState _RedState;
        public TowerLightState RedState
        {
            get => _RedState;
            set
            {
                var oldVal = _RedState;
                if (_RedState != value)
                {
                    SetProperty(ref _RedState, value);
                    _Messenger?.Send(new LogMessage(LogSource.UI, "紅燈", "狀態改變", $"{oldVal.ToString()} > {value.ToString()}"));
                    UpdateRedBlink();
                }
            }
        }

        private TowerLightState _YellowState;
        public TowerLightState YellowState
        {
            get => _YellowState;
            set
            {
                var oldVal = _YellowState;
                if (_YellowState != value)
                {
                    SetProperty(ref _YellowState, value);
                    _Messenger?.Send(new LogMessage(LogSource.UI, "黃燈", "狀態改變", $"{oldVal.ToString()} > {value.ToString()}"));
                    UpdateYellowBlink();
                }
            }
        }

        private TowerLightState _GreenState;
        public TowerLightState GreenState
        {
            get => _GreenState;
            set
            {
                var oldVal = _GreenState;
                if (_GreenState != value)
                {
                    SetProperty(ref _GreenState, value);
                    _Messenger?.Send(new LogMessage(LogSource.UI, "綠燈", "狀態改變", $"{oldVal.ToString()} > {value.ToString()}"));
                    UpdateGreenBlink();
                }
            }
        }

        private bool _IsRedLightOn;
        public bool IsRedLightOn
        {
            get => _IsRedLightOn;
            set
            {
                SetProperty(ref _IsRedLightOn, value);
            }
        }

        private bool _IsYellowLightOn;
        public bool IsYellowLightOn
        {
            get => _IsYellowLightOn;
            set
            {
                SetProperty(ref _IsYellowLightOn, value);
            }
        }

        private bool _IsGreenLightOn;
        public bool IsGreenLightOn
        {
            get => _IsGreenLightOn;
            set
            {
                SetProperty(ref _IsGreenLightOn, value);
            }
        }

        #region Blink Control

        private DispatcherTimer _RedBlinkTimer;
        private void UpdateRedBlink()
        {
            if (_RedBlinkTimer == null)
            {
                _RedBlinkTimer = new DispatcherTimer();
                _RedBlinkTimer.Interval = TimeSpan.FromMilliseconds(500);
                _RedBlinkTimer.Tick += (s, e) =>
                {
                    if (RedState == TowerLightState.Blink)
                        IsRedLightOn = !IsRedLightOn;
                    else
                        IsRedLightOn = (RedState == TowerLightState.On);
                };
            }

            if (RedState == TowerLightState.Blink)
            {
                if (!_RedBlinkTimer.IsEnabled)
                {
                    IsRedLightOn = true; // 進入閃爍狀態時先亮
                    _RedBlinkTimer.Start();
                }
            }
            else
            {
                _RedBlinkTimer.Stop();
                IsRedLightOn = (RedState == TowerLightState.On);
            }
        }

        private DispatcherTimer _YellowBlinkTimer;
        private void UpdateYellowBlink()
        {
            if (_YellowBlinkTimer == null)
            {
                _YellowBlinkTimer = new DispatcherTimer();
                _YellowBlinkTimer.Interval = TimeSpan.FromMilliseconds(500);
                _YellowBlinkTimer.Tick += (s, e) =>
                {
                    if (YellowState == TowerLightState.Blink)
                        IsYellowLightOn = !IsYellowLightOn;
                    else
                        IsYellowLightOn = (RedState == TowerLightState.On);
                };
            }

            if (YellowState == TowerLightState.Blink)
            {
                if (!_YellowBlinkTimer.IsEnabled)
                {
                    IsYellowLightOn = true; // 進入閃爍狀態時先亮
                    _YellowBlinkTimer.Start();
                }
            }
            else
            {
                _YellowBlinkTimer.Stop();
                IsYellowLightOn = (YellowState == TowerLightState.On);
            }
        }

        private DispatcherTimer _GreenBlinkTimer;
        private void UpdateGreenBlink()
        {
            if (_GreenBlinkTimer == null)
            {
                _GreenBlinkTimer = new DispatcherTimer();
                _GreenBlinkTimer.Interval = TimeSpan.FromMilliseconds(500);
                _GreenBlinkTimer.Tick += (s, e) =>
                {
                    if (GreenState == TowerLightState.Blink)
                        IsGreenLightOn = !IsGreenLightOn;
                    else
                        IsGreenLightOn = (RedState == TowerLightState.On);
                };
            }

            if (GreenState == TowerLightState.Blink)
            {
                if (!_GreenBlinkTimer.IsEnabled)
                {
                    IsGreenLightOn = true; // 進入閃爍狀態時先亮
                    _GreenBlinkTimer.Start();
                }
            }
            else
            {
                _GreenBlinkTimer.Stop();
                IsGreenLightOn = (GreenState == TowerLightState.On);
            }
        }

        #endregion
    }
}
