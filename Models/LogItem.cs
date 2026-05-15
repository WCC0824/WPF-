using System;

namespace SerialAssistant.Models
{
    public class LogItem
    {
        public DateTime Time { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public bool IsHex { get; set; } = false;

        public string DisplayText => $"[{Time:HH:mm:ss.fff}] [{Type}] {Content}";
    }
}