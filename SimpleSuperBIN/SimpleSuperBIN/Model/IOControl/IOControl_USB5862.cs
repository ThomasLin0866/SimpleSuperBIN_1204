using Automation.BDaq;
using System.Diagnostics;
using SimpleSuperBIN.Interface;
using CommunityToolkit;
using CommunityToolkit.Mvvm.Messaging;
using Win_IOController.Interface;
using Win_IOController.Enum;
using Win_IOController.Model.IOControl;

namespace SimpleSuperBIN.Model.IOControl
{
    public class IOControl_USB5862 : IIOActionControl, IDisposable
    {
        private readonly IMessenger _messenger;

        private readonly IIOControl _iOControl;

        public IOAddress LightGreen { get; private set; }
        public IOAddress LightRed { get; private set; }
        public IOAddress LightYellow { get; private set; }

        private bool _isDisposed = false; // 用於 Dispose 模式

        public IOControl_USB5862(IMessenger messenger, IIOControl iOControl)
        {
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
            _iOControl = iOControl ?? throw new ArgumentNullException(nameof(iOControl));
            LoadIoAddresses();
        }

        public IOControl_USB5862(IMessenger messenger, string deviceName)
        {
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
            _iOControl = new Win_IOController.Model.IOControl.IOControl(_messenger);
            _iOControl.Open(deviceName, IOControlVendor.Advantech, IOControlBoardType.USB);
            LoadIoAddresses();
        }

        public bool Open(string deviceName = "USB-5862,BID#0", IOControlVendor vendor = IOControlVendor.Advantech, IOControlBoardType boardType = IOControlBoardType.USB)
        {
            try
            {
                if (_iOControl.Open(deviceName, vendor, boardType))
                {
                    LogInfo($"設備 '{deviceName}' 成功開啟。");
                    return true;
                }
                else
                {
                    LogError($"設備 '{deviceName}' 開啟失敗。", "Open");
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogError($"開啟設備 '{deviceName}' 時發生例外。", "Open", ex);
                return false;
            }
        }

        public bool Close()
        {
            try
            {
                _iOControl.Close();
                LogInfo("設備已關閉。");
                return true;
            }
            catch (Exception ex)
            {
                LogError("關閉設備時發生例外。", "Close", ex);
                return false;
            }
        }

        private void LoadIoAddresses()
        {
            // 這些地址可以考慮從設定檔讀取以增加靈活性
            LightRed = new IOAddress { Port = 1, Bit = 0 };
            LightYellow = new IOAddress { Port = 1, Bit = 1 };
            LightGreen = new IOAddress { Port = 1, Bit = 2 };
        }

        public void LightRedOn() => SetLightState(LightRed, LightGreen, LightYellow);
        public void LightGreenOn() => SetLightState(LightGreen, LightYellow, LightRed);
        public void LightYellowOn() => SetLightState(LightYellow, LightGreen, LightRed);

        private void SetLightState(IOAddress targetOn, IOAddress targetOff1, IOAddress targetOff2)
        {
            try
            {
                // 先關閉其他燈，再開啟目標燈，以避免短時間內多個燈同時亮（如果硬體不允許）
                _iOControl.DoSetIOByBit(targetOff1.Port, targetOff1.Bit, 0); // OFF
                //Thread.Sleep(50); // 如果確實需要硬體反應時間，可以保留一個較短的延遲
                _iOControl.DoSetIOByBit(targetOff2.Port, targetOff2.Bit, 0); // OFF
                //Thread.Sleep(50);
                _iOControl.DoSetIOByBit(targetOn.Port, targetOn.Bit, 1);   // ON
                LogInfo($"燈號 {GetLightName(targetOn)} 已開啟。");
            }
            catch (Exception ex)
            {
                LogError($"設定燈號狀態時發生例外。", $"SetLightState ({GetLightName(targetOn)})", ex);
            }
        }

        // 輔助方法，用於日誌記錄
        private string GetLightName(IOAddress lightAddress)
        {
            if (lightAddress == LightRed) return "Red";
            if (lightAddress == LightYellow) return "Yellow";
            if (lightAddress == LightGreen) return "Green";
            return "Unknown";
        }

        private void LogError(string message, string operation, Exception ex = null)
        {
            string fullMessage = $"IOActionControl ({operation}): {message}";
            if (ex != null)
            {
                fullMessage += $"\nException: {ex.Message}"; // 只記錄 Message 可能不夠，ToString() 更完整
            }
            Trace.TraceError(fullMessage + (ex != null ? $"\nStackTrace: {ex.StackTrace}" : ""));
            _messenger.Send(fullMessage);
        }

        private void LogInfo(string message, string operation = "")
        {
            string fullMessage = $"IOActionControl ({operation}): {message}";
            Trace.TraceInformation(fullMessage);
            _messenger.Send(fullMessage);
        }


        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_isDisposed)
            {
                if (disposing)
                {
                    // 釋放受控資源 (例如解除 Messenger 訂閱)
                    // _messenger.Unregister<IOControlEventData>(this); // 如果仍然訂閱
                    Close(); // 確保在 Dispose 時也關閉設備
                }
                // 釋放非受控資源 (如果有的話)
                _isDisposed = true;
            }
        }

    }
}
