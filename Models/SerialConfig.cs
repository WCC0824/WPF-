using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SerialAssistant.Models
{
    public class SerialConfig
    {
        public string PortName { get; set; } = string.Empty;
        public int BaudRate { get; set; } = 9600;
        public int DataBits { get; set; } = 8;
        public string Parity { get; set; } = "None";
        public string StopBits { get; set; } = "One";
        public string Encoding { get; set; } = "UTF-8";
        public string EndChar { get; set; } = "\r\n";
        public int Timeout { get; set; } = 5000;
        public int RetryCount { get; set; } = 3;
    }
}