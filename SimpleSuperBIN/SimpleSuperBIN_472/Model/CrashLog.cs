using System;
using System.IO;
using System.Text;

namespace SimpleSuperbIN_472.Model
{
    /// <summary>
    /// 未處理例外記錄：即時寫入 Logs\Crash-yyyy-MM-dd.log（與 RecipeTrace 同資料夾，每天一個檔）。
    /// 每行格式：時間 | 來源 | 完整例外資訊（含型別、訊息、堆疊、InnerException）。
    /// 寫檔失敗一律吞掉，不可影響既有的崩潰/關閉流程。
    /// </summary>
    public static class CrashLog
    {
        private static readonly object _lock = new object();

        public static string LogDirectory => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");

        public static void Write(string source, object exceptionObject)
        {
            var ex = exceptionObject as Exception;
            string detail = ex != null ? ex.ToString() : (exceptionObject?.ToString() ?? "(null)");
            WriteCore(source, detail);
        }

        private static void WriteCore(string source, string detail)
        {
            try
            {
                var now = DateTime.Now;
                string line = $"{now:yyyy-MM-dd HH:mm:ss.fff} | {source} | {Flatten(detail)}";

                lock (_lock)
                {
                    Directory.CreateDirectory(LogDirectory);
                    string path = Path.Combine(LogDirectory, $"Crash-{now:yyyy-MM-dd}.log");
                    File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // 崩潰記錄本身失敗時不可再丟例外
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
