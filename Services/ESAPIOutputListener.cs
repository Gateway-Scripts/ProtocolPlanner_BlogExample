using System;
using System.Diagnostics;

namespace ProtocolPlanner.Services
{
    public class ESAPIOutputListener : TraceListener
    {
        private readonly Action<string> _onMessageReceived;

        public ESAPIOutputListener(Action<string> onMessageReceived)
        {
            _onMessageReceived = onMessageReceived;
        }

        public override void Write(string message)
        {
            // Handle partial messages
            if (!string.IsNullOrWhiteSpace(message))
            {
                _onMessageReceived?.Invoke(message);
            }
        }

        public override void WriteLine(string message)
        {
            if (!string.IsNullOrWhiteSpace(message) && !message.StartsWith("The thread") && !message.StartsWith("Information"))
            {
                _onMessageReceived?.Invoke(message);
            }
        }
    }
}
