using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using SimpleSuperbIN_472.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel.ControlModel
{
    /// <summary>要求重新載入並套用某個 Recipe 的訊息（由 RecipeTrace 視窗雙擊 LOAD_PARA 觸發）。</summary>
    public class RecipeTraceReloadRequestMessage
    {
        public string FilePath { get; }

        public RecipeTraceReloadRequestMessage(string filePath)
        {
            FilePath = filePath;
        }
    }

    /// <summary>HOME 頁 RECIPE 視窗：顯示 RecipeTrace 最近記錄，最新的在最上面。</summary>
    public class RecipeTraceListModel : NotifyObjectBase
    {
        public const int MaxCount = 100;

        private readonly IMessenger _Messenger;

        public ObservableCollection<RecipeTraceEntry> Entries { get; } = new ObservableCollection<RecipeTraceEntry>();

        public RecipeTraceListModel(IMessenger messenger)
        {
            _Messenger = messenger;
            foreach (var entry in RecipeTrace.ReadToday(MaxCount))
                Entries.Insert(0, entry);

            // 與主程式同生命週期，不需取消訂閱
            RecipeTrace.EntryWritten += OnEntryWritten;
        }

        /// <summary>雙擊 LOAD_PARA 記錄時，解析檔案路徑並送出重載請求。</summary>
        public void ReloadRecipe(RecipeTraceEntry entry)
        {
            if (entry == null || entry.Event != "LOAD_PARA") return;
            string filePath = ParseFilePath(entry.Detail);
            if (string.IsNullOrEmpty(filePath)) return;
            _Messenger?.Send(new RecipeTraceReloadRequestMessage(filePath));
        }

        private static string ParseFilePath(string detail)
        {
            if (string.IsNullOrEmpty(detail)) return null;
            const string key = "File=";
            int start = detail.IndexOf(key, StringComparison.Ordinal);
            if (start < 0) return null;
            start += key.Length;
            int end = detail.IndexOf(';', start);
            string path = end < 0 ? detail.Substring(start) : detail.Substring(start, end - start);
            return string.IsNullOrWhiteSpace(path) ? null : path.Trim();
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
