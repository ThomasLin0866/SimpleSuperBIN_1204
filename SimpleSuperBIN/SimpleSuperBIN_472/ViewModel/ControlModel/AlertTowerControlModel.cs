using System;
using System.Collections.Generic;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Messaging;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperBIN_472.ViewModel.ControlModel
{
    public class AlertTowerState
    {
        public bool Red { get; set; }
        public bool Yellow { get; set; }
        public bool Green { get; set; }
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
                    Red = (i & 4) != 0,
                    Yellow = (i & 2) != 0,
                    Green = (i & 1) != 0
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

        private bool _isRedLightOn;
        public bool IsRedLightOn
        {
            get => _isRedLightOn;
            set
            {
                bool oldVal = _isRedLightOn;
                if (_isRedLightOn != value)
                {
                    _isRedLightOn = value;
                    _Messenger?.Send(new LogMessage(LogSource.UI, "紅燈", "狀態改變", $"{oldVal.ToString()} > {value.ToString()}"));
                    OnPropertyChanged(nameof(IsRedLightOn));
                    UpdateRedBlink();
                }
            }
        }

        private bool _isYellowLightOn;
        public bool IsYellowLightOn
        {
            get => _isYellowLightOn;
            set
            {
                bool oldVal = _isYellowLightOn;
                if (_isYellowLightOn != value)
                {
                    _isYellowLightOn = value;
                    _Messenger?.Send(new LogMessage(LogSource.UI, "黃燈", "狀態改變", $"{oldVal.ToString()} > {value.ToString()}"));
                    OnPropertyChanged(nameof(IsYellowLightOn));
                    UpdateYellowBlink();
                }
            }
        }

        private bool _isGreenLightOn;
        public bool IsGreenLightOn
        {
            get => _isGreenLightOn;
            set
            {
                bool oldVal = _isGreenLightOn;
                if (_isGreenLightOn != value)
                {
                    _isGreenLightOn = value;
                    _Messenger?.Send(new LogMessage(LogSource.UI, "綠燈", "狀態改變", $"{oldVal.ToString()} > {value.ToString()}"));
                    OnPropertyChanged(nameof(IsGreenLightOn)); UpdateGreenBlink();
                }
            }
        }

        #region Blink Control

        private bool _isRedLightVisible;
        public bool IsRedLightVisible
        {
            get => _isRedLightVisible;
            set
            {
                if (_isRedLightVisible != value)
                {
                    _isRedLightVisible = value;
                    OnPropertyChanged(nameof(IsRedLightVisible));
                }
            }
        }

        private DispatcherTimer _redBlinkTimer;
        private void UpdateRedBlink()
        {
            if (_redBlinkTimer == null)
            {
                _redBlinkTimer = new DispatcherTimer();
                _redBlinkTimer.Interval = TimeSpan.FromMilliseconds(500);
                _redBlinkTimer.Tick += (s, e) =>
                {
                    if (IsRedLightOn)
                        IsRedLightVisible = !IsRedLightVisible;
                    else
                        IsRedLightVisible = false;
                };
            }

            if (IsRedLightOn)
            {
                IsRedLightVisible = true; // 先亮
                _redBlinkTimer.Start();
            }
            else
            {
                _redBlinkTimer.Stop();
                IsRedLightVisible = false;
            }
        }

        private bool _isYellowLightVisible;
        public bool IsYellowLightVisible
        {
            get => _isYellowLightVisible;
            set
            {
                if (_isYellowLightVisible != value)
                {
                    _isYellowLightVisible = value;
                    OnPropertyChanged(nameof(IsYellowLightVisible));
                }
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
                    if (IsYellowLightOn)
                        IsYellowLightVisible = !IsYellowLightVisible;
                    else
                        IsYellowLightVisible = false;
                };
            }

            if (IsYellowLightOn)
            {
                IsYellowLightVisible = true; // 先亮
                _YellowBlinkTimer.Start();
            }
            else
            {
                _YellowBlinkTimer.Stop();
                IsYellowLightVisible = false;
            }
        }


        private bool _isGreenLightVisible;
        public bool IsGreenLightVisible
        {
            get => _isGreenLightVisible;
            set
            {
                if (_isGreenLightVisible != value)
                {
                    _isGreenLightVisible = value;
                    OnPropertyChanged(nameof(IsGreenLightVisible));
                }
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
                    if (IsGreenLightOn)
                        IsGreenLightVisible = !IsGreenLightVisible;
                    else
                        IsGreenLightVisible = false;
                };
            }

            if (IsGreenLightOn)
            {
                IsGreenLightVisible = true; // 先亮
                _GreenBlinkTimer.Start();
            }
            else
            {
                _GreenBlinkTimer.Stop();
                IsGreenLightVisible = false;
            }
        }

        #endregion
    }
}
