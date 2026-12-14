using System;
using System.Collections.ObjectModel;
using System.Windows;
using SimpleSuperbIN_472.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel.ControlModel
{
    /// <summary>HOME 頁 RECIPE 視窗：顯示 RecipeTrace 最近記錄，最新的在最上面。</summary>
    public class RecipeTraceListModel : NotifyObjectBase
    {
        public const int MaxCount = 100;

        public ObservableCollection<RecipeTraceEntry> Entries { get; } = new ObservableCollection<RecipeTraceEntry>();

        public RecipeTraceListModel()
        {
            foreach (var entry in RecipeTrace.ReadToday(MaxCount))
                Entries.Insert(0, entry);

            // 與主程式同生命週期，不需取消訂閱
            RecipeTrace.EntryWritten += OnEntryWritten;
        }

        private void OnEntryWritten(RecipeTraceEntry entry)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) return;

            dispatcher.BeginInvoke(new Action(() =>
            {
                Entries.Insert(0, entry);
                while (Entries.Count > MaxCount)
                    Entries.RemoveAt(Entries.Count - 1);
            }));
        }
    }
}
