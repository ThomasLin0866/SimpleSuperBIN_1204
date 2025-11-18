using System;
using Win_IOController_DLL.Event;

namespace SimpleSuperbIN_472.Event
{
    public class IOMessage
    {
        public IOControlEventData _iOControlEventData { get; }
        public string Text { get; }
        public DateTime Timestamp { get; }

        public IOMessage(IOControlEventData iOControlEventData, string msg = "")
        {
            Text = msg;
            Timestamp = DateTime.Now;
            _iOControlEventData = iOControlEventData;
        }
    }
}
