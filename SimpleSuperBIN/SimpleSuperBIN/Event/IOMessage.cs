using Win_IOController.Event;

namespace SimpleSuperBIN.Event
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
