using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace SimpleSuperbIN_472.Model
{
    public class RecipeTraceEntry
    {
        public string Time { get; set; } = "";
        public string Account { get; set; } = "";
        public string Event { get; set; } = "";
        public string Detail { get; set; } = "";
    }

    /// <summary>
    /// RECIPE 使用追蹤記錄：即時寫入 Logs\RecipeTrace-yyyy-MM-dd.log，每天一個檔，不自動清理。
    /// 每行格式：時間 | 帳號 | 事件 | 內容
    /// </summary>
    public static class RecipeTrace
    {
        public const string DefaultAccount = "Operator";

        private static readonly object _lock = new object();
        private static string _currentAccount = DefaultAccount;

        /// <summary>目前登入帳號；登出、登入失敗、取消登入時回到 Operator。</summary>
        public static string CurrentAccount
        {
            get { lock (_lock) { return _currentAccount; } }
            set
            {
                lock (_lock)
                {
                    _currentAccount = string.IsNullOrWhiteSpace(value) ? DefaultAccount : value.Trim();
                }
            }
        }

        public static string LogDirectory => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");

        /// <summary>寫檔成功後觸發，可能在非 UI 執行緒上；訂閱者自行切回 UI 執行緒。</summary>
        public static event Action<RecipeTraceEntry> EntryWritten;

        public static void Write(string eventName, string detail = "")
        {
            RecipeTraceEntry entry = null;
            try
            {
                var now = DateTime.Now;
                string flatDetail = Flatten(detail);
                string account = CurrentAccount;
                string line = $"{now:yyyy-MM-dd HH:mm:ss.fff} | {account} | {eventName} | {flatDetail}";

                lock (_lock)
                {
                    Directory.CreateDirectory(LogDirectory);
                    string path = Path.Combine(LogDirectory, $"RecipeTrace-{now:yyyy-MM-dd}.log");
                    File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                }

                entry = new RecipeTraceEntry
                {
                    Time = now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                    Account = account,
                    Event = eventName,
                    Detail = flatDetail
                };
            }
            catch (Exception ex)
            {
                // 追蹤記錄失敗不可影響操作與製程
                Debug.WriteLine($"RecipeTrace write failed: {ex.Message}");
            }

            if (entry == null) return;
            try
            {
                EntryWritten?.Invoke(entry);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RecipeTrace notify failed: {ex.Message}");
            }
        }

        /// <summary>讀取今天記錄檔最後 maxCount 筆，由舊到新。</summary>
        public static List<RecipeTraceEntry> ReadToday(int maxCount)
        {
            var result = new List<RecipeTraceEntry>();
            try
            {
                string path = Path.Combine(LogDirectory, $"RecipeTrace-{DateTime.Now:yyyy-MM-dd}.log");
                string[] lines;
                lock (_lock)
                {
                    if (!File.Exists(path)) return result;
                    lines = File.ReadAllLines(path, Encoding.UTF8);
                }

                foreach (var line in lines.Skip(Math.Max(0, lines.Length - maxCount)))
                {
                    var parts = line.Split(new[] { " | " }, 4, StringSplitOptions.None);
                    if (parts.Length < 3) continue;
                    result.Add(new RecipeTraceEntry
                    {
                        Time = parts[0],
                        Account = parts[1],
                        Event = parts[2],
                        Detail = parts.Length > 3 ? parts[3] : ""
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RecipeTrace read failed: {ex.Message}");
            }
            return result;
        }

        private static string Flatten(string text)
        {
            return string.IsNullOrEmpty(text)
                ? ""
                : text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
        }
    }
}
