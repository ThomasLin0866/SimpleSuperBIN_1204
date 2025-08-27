using System;
using System.Collections.Generic;
using System.Diagnostics;
using SimpleSuperBIN.Interface;
using SimpleSuperBIN.ViewModel;
using Win_SuperBBase_DLL.Interface;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperBIN.Model.Manager
{
    public class ViewModelManager : IViewModelManager
    {
        private readonly IList<NotifyObjectBase> _notifyObjectBaseList = new List<NotifyObjectBase>();


        #region Singleton Implementation
        private static IViewModelManager _instance = null;
        private static readonly object Padlock = new object();

        private ViewModelManager()
        {

        }

        public static IViewModelManager Instance
        {
            get
            {
                lock (Padlock)
                {
                    if (_instance == null)
                    {
                        _instance = new ViewModelManager();
                    }
                    return _instance;
                }
            }
        }
        #endregion

        public void AddChildren(NotifyObjectBase childUserControl)
        {
            if (childUserControl == null)
                return;

            if (!_notifyObjectBaseList.Contains(childUserControl))
            {
                _notifyObjectBaseList.Add(childUserControl);
            }
        }

        public void DisposeAll()
        {
            foreach (var notifyObjectBase in _notifyObjectBaseList)
            {
                try
                {
                    notifyObjectBase.Dispose();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to Dispose {notifyObjectBase.ModelName} with exception {ex.InnerException}");
                }
            }
        }
    }
}