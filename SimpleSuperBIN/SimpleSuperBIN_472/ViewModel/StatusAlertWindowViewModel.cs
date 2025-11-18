using CommunityToolkit.Mvvm.Messaging;
using System;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    public class StatusAlertWindowViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "DataBaseWindowViewModel";
        private readonly IMessenger _Messenger;
        public StatusAlertWindowViewModel(IMessenger messenger)
        {
            _Messenger = messenger;

            CloseWindowCommand = new RelayCommand(_ =>
            {
                CloseWindow?.Invoke();
            });
        }

        #region Fields

        public event Action CloseWindow;

        #endregion

        #region Commands

        public RelayCommand CloseWindowCommand { get; private set; }

        #endregion
    }
}
