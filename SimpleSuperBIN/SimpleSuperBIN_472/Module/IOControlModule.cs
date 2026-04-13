using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Win_IOController_DLL.Enum;
using Win_IOController_DLL.Event;
using Win_IOController_DLL.Service;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.SQLite;

namespace SimpleSuperbIN_472.Module
{
    public class IOControlModule : IDisposable
    {
        public IOControlService IOService { get; private set; }
        public ObservableCollection<DioSettingModel> DIPorts => IOService.DIPorts;
        public ObservableCollection<DioSettingModel> DOPorts => IOService.DOPorts;
        public ObservableCollection<DioSettingModel> DIOFlags => IOService.DIOFlags;

        public event EventHandler<IOStatusChangedEventArgs> StatusChanged;

        private readonly IMessenger _Messenger;
        public bool IsOpen => IOService != null && IOService.IsOpen;

        public IOControlModule(IMessenger messenger, IEnumerable<DioSettingModel> dioSettings, IOControlVendor vendor, IOControlBoardType boardType, int pollingInterval)
        {
            _Messenger = messenger;
            IOService = new IOControlService(dioSettings, vendor, boardType);
            IOService.PollingInterval = pollingInterval;
            IOService.StatusChanged += IOService_StatusChanged;
        }

        private void IOService_StatusChanged(object s, IOStatusChangedEventArgs e)
        {
            StatusChanged?.Invoke(s, e);
            //foreach (var model in DOPorts)
            //    (model.SetValueCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        public bool Open(string profileName) => IOService.Open(profileName);

        public void ToggleDO(int port, int bit)
        {
            DioSettingModel targetPort = null;
            targetPort = DOPorts.FirstOrDefault(cell => cell.Port == port);

            // 取得目前該 Port 的值
            byte value = 0;
            var Bits = DOPorts.Where(cell => cell.Port == port).ToList();
            foreach (var cell in Bits)
            {
                if (cell.Value) value |= (byte)(1 << cell.Bit);
            }

            // 寫入 DO
            //IOService.WriteDO(port, value);
            IOService.WriteDOBit(port, bit, value);
            targetPort.Value = ((value >> targetPort.Bit) & 0x01) != 0;
            _Messenger?.Send(new LogMessage(LogSource.SYS, "IO訊號變化", $"{targetPort.Name}", $"{targetPort.Value}"));
        }

        public void Dispose()
        {
            IOService.StatusChanged -= IOService_StatusChanged;
            IOService.Dispose();
        }
    }
}
