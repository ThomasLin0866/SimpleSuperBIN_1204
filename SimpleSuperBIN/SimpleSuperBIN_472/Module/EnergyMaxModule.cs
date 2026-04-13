using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Threading.Tasks;
using Win_EnergyMax_DLL.ViewModel.ControlModel;

namespace SimpleSuperbIN_472.Module
{
    public class EnergyMaxModule : IDisposable
    {
        public EnergyMaxUserControlModel ControlVM { get; private set; }
        private bool _isInitializing = false;

        public bool IsConnected => ControlVM?.IsConnected ?? false;
        public double EnergyValue => ControlVM?.EnergyMaxValue ?? 0.0;
        public string EnergyUnit => ControlVM?.EnergyMaxUnit ?? "mJ";

        public EnergyMaxModule(IMessenger messenger)
        {
            ControlVM = new EnergyMaxUserControlModel(messenger);
        }

        public async Task<bool> ConnectAsync()
        {
            if (ControlVM == null) return false;
            _isInitializing = true;
            var ok = await ControlVM.Connect();
            _isInitializing = false;
            return ok;
        }

        public async Task DisconnectAsync()
        {
            if (ControlVM != null && ControlVM.IsConnected)
                await ControlVM.DisconnectAsync();
        }

        public void Dispose()
        {
            Task.Run(async () => await DisconnectAsync()).Wait(2000);
            ControlVM = null;
        }
    }
}