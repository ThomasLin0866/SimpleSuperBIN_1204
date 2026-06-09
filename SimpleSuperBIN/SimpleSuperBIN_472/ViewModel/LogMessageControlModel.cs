using System;
using System.Linq;
using System.Text;
using Win_SuperBBase_DLL.ViewModel;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using Win_SuperBBase_DLL.Model;
using System.Windows;
using System.IO;
using System.Reflection;

namespace SimpleSuperbIN_472.ViewModel
{
    public enum LogListUpdateMode
    {
        InsertAtTop = 0,
        InsertAtBottom = 1
    }

    public enum LogListClearMode
    {
        ClearWhenMaxReached = 0,
        RemoveOldest = 1
    }

    public class LogMessageControlModel : NotifyObjectBase, IDisposable
    {
        public override string ModelName { get; set; } = "LogMessageControlModel";

        public LogMessageControlModel(IMessenger messenger)
        {
            _messenger = messenger;
            _messenger.Register<LogMessage>(this, (r, m) =>
            {
                if (!_Disposed)
                    AddLog(m);
            });
        }

        public new void Dispose()
        {
            base.Dispose();
        }

        #region Fields

        private readonly IMessenger _messenger;
        private ObservableCollection<string> _LogList = new ObservableCollection<string>();
        private bool _Disposed = false;

        #endregion

        #region Properties

        public int MaxLogCount { get; set; } = 100;
        public LogListUpdateMode UpdateMode { get; set; } = LogListUpdateMode.InsertAtTop;
        public LogListClearMode ClearMode { get; set; } = LogListClearMode.RemoveOldest;

        public ObservableCollection<string> LogList
        {
            get { return _LogList; }
            set
            {
                if (_LogList != value)
                {
                    _LogList = value;
                    OnPropertyChanged(nameof(LogList));
                }
            }
        }

        public void AddLog(LogMessage logMessage)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                string log = $"{logMessage.TimeStamp:HH:mm:ss.fff}";
                if (string.IsNullOrEmpty(logMessage.LogEntry.ClassName))
                {
                    log = $"{log}\t{logMessage.Source}\t{logMessage.SimpleContent}\t{logMessage.Content}\t{logMessage.Detail}";
                }
                else
                {
                    log = $"{log}[{logMessage.LogEntry.Level}][{logMessage.LogEntry.ClassName}][{logMessage.Content}]{logMessage.Detail}";
                }
                if (logMessage.Detail == "Dispose")
                {
                    _Disposed = true;
                }
                if (LogList.Count >= MaxLogCount)
                {
                    if (ClearMode == LogListClearMode.RemoveOldest)
                    {
                        if (UpdateMode == LogListUpdateMode.InsertAtTop)
                        {
                            LogList.RemoveAt(MaxLogCount - 1);
                        }
                        else
                        {
                            LogList.RemoveAt(0);
                        }
                    }
                    else if (ClearMode == LogListClearMode.ClearWhenMaxReached)
                    {
                        SaveLogToFile();
                        LogList.Clear();
                    }
                }
                if (UpdateMode == LogListUpdateMode.InsertAtTop)
                {
                    LogList.Insert(0, log);
                }
                else
                {
                    LogList.Add(log);
                }
            });
        }

        public void SaveLogToFile(string logDir = "", string fileName = "")
        {
            if (string.IsNullOrEmpty(logDir))
            {
                logDir = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Files");
                Directory.CreateDirectory(logDir);
                logDir = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Files\\Logs");
                Directory.CreateDirectory(logDir);
            }
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = $"SystemLog-{DateTime.Now.ToString("yyyy-MM-dd-HH")}.log";
            }
            string filePath = Path.Combine(logDir, fileName);
            var lines = LogList.ToList();
            File.WriteAllLines(filePath, lines, Encoding.UTF8);
        }

        public void ClearLog()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                LogList.Clear();
            });
        }

        #endregion

        #region Commands

        #endregion
    }
}
