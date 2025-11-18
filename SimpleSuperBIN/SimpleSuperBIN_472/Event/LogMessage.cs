using System;

namespace SimpleSuperbIN_472.Event
{
    public class LogMessage
    {
        public string ClassName { get; }
        public string FuncionName { get; }
        public string Text { get; }
        public DateTime Timestamp { get; }

        public LogMessage(string className, string functionName, string msg = "")
        {
            ClassName = className;
            FuncionName = functionName;
            Text = msg;
            Timestamp = DateTime.Now;
        }
    }
}
