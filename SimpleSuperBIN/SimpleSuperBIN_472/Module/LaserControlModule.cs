using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Threading.Tasks;
using Win_LaserControl.ViewModel;
using Win_LaserControl_DLL.Core;

namespace SimpleSuperbIN_472.Module
{
    public class LaserControlModule : IDisposable
    {
        public LaserControlModel ControlVM { get; private set; }
        public bool IsConnected => ControlVM?.IsConnected ?? false;
        public ILaserService CurrentLaser => ControlVM?.CurrentLaser;
        public double AttenuationValue => ControlVM?.LaserAttenuator ?? 0.0;

        public LaserControlModule(IMessenger messenger)
        {
            ControlVM = new LaserControlModel();
        }

        public async Task<bool> ConnectAsync()
        {
            if (ControlVM == null) return false;
            return await ControlVM.ConnectAsync();
        }

        public async Task DisconnectAsync()
        {
            if (ControlVM != null && ControlVM.IsConnected)
                await ControlVM.StopAsync();
        }

        public async Task StopAsync()
        {
            if (ControlVM != null)
                await ControlVM.StopAsync();
        }

        public async Task ShutdownAsync()
        {
            if (ControlVM != null)
                await ControlVM.ShutdownAsync();
        }
        
        public void Dispose()
        {
            Task.Run(async () => await DisconnectAsync()).Wait(2000);
            ControlVM = null;
        }
    }
}