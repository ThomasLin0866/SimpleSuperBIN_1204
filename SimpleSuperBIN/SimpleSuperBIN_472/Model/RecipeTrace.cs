using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace SimpleSuperbIN_472.Model
{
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

        public static void Write(string eventName, string detail = "")
        {
            try
            {
                var now = DateTime.Now;
                string line = $"{now:yyyy-MM-dd HH:mm:ss.fff} | {CurrentAccount} | {eventName} | {Flatten(detail)}";

                lock (_lock)
                {
                    Directory.CreateDirectory(LogDirectory);
                    string path = Path.Combine(LogDirectory, $"RecipeTrace-{now:yyyy-MM-dd}.log");
                    File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                // 追蹤記錄失敗不可影響操作與製程
                Debug.WriteLine($"RecipeTrace write failed: {ex.Message}");
            }
        }

        private static string Flatten(string text)
        {
            return string.IsNullOrEmpty(text)
                ? ""
                : text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
        }
    }
}
