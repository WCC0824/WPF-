using SerialAssistant.Common;
using SerialAssistant.Models;
using SerialAssistant.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Windows;
using System.Windows.Input;

namespace SerialAssistant.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly SerialPortService _serialPortService;

        private string _portName = string.Empty;
        private int _baudRate = 9600;
        private int _dataBits = 8;
        private string _parity = "None";
        private string _stopBits = "One";
        private string _encoding = "UTF-8";
        private string _endChar = "\r\n";
        private int _timeout = 5000;
        private int _retryCount = 3;

        private string _sendText = string.Empty;
        private bool _sendHex;
        private bool _sendAutoLine;

        private bool _receiveHex;
        private bool _receiveAutoScroll;

        private bool _isPortOpen;
        private string _statusMessage = "就绪";

        public ObservableCollection<string> PortNames { get; } = new ObservableCollection<string>();
        public ObservableCollection<int> BaudRates { get; } = new ObservableCollection<int> { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 };
        public ObservableCollection<int> DataBitsList { get; } = new ObservableCollection<int> { 5, 6, 7, 8 };
        public ObservableCollection<string> ParityList { get; } = new ObservableCollection<string> { "None", "Odd", "Even", "Mark", "Space" };
        public ObservableCollection<string> StopBitsList { get; } = new ObservableCollection<string> { "One", "Two", "OnePointFive" };
        public ObservableCollection<string> EncodingList { get; } = new ObservableCollection<string> { "UTF-8", "GB2312", "ASCII", "Unicode" };
        public ObservableCollection<string> EndCharList { get; } = new ObservableCollection<string> { "\r\n", "\r", "\n", "" };

        public ObservableCollection<LogItem> ReceiveLogs { get; } = new ObservableCollection<LogItem>();

        public ICommand RefreshPortsCommand { get; }
        public ICommand OpenPortCommand { get; }
        public ICommand ClosePortCommand { get; }
        public ICommand SendDataCommand { get; }
        public ICommand ClearLogsCommand { get; }
        public ICommand SaveLogsCommand { get; }

        public MainViewModel()
        {
            _serialPortService = new SerialPortService();
            _serialPortService.SetCallbacks(OnDataReceived, OnError);

            RefreshPortsCommand = new RelayCommand(RefreshPorts);
            OpenPortCommand = new RelayCommand(OpenPort);
            ClosePortCommand = new RelayCommand(ClosePort);
            SendDataCommand = new RelayCommand(SendData);
            ClearLogsCommand = new RelayCommand(ClearLogs);
            SaveLogsCommand = new RelayCommand(SaveLogs);

            RefreshPorts();
        }

        public string PortName
        {
            get => _portName;
            set => SetProperty(ref _portName, value);
        }

        public int BaudRate
        {
            get => _baudRate;
            set => SetProperty(ref _baudRate, value);
        }

        public int DataBits
        {
            get => _dataBits;
            set => SetProperty(ref _dataBits, value);
        }

        public string Parity
        {
            get => _parity;
            set => SetProperty(ref _parity, value);
        }

        public string StopBits
        {
            get => _stopBits;
            set => SetProperty(ref _stopBits, value);
        }

        public string Encoding
        {
            get => _encoding;
            set => SetProperty(ref _encoding, value);
        }

        public string EndChar
        {
            get => _endChar;
            set => SetProperty(ref _endChar, value);
        }

        public int Timeout
        {
            get => _timeout;
            set => SetProperty(ref _timeout, value);
        }

        public int RetryCount
        {
            get => _retryCount;
            set => SetProperty(ref _retryCount, value);
        }

        public string SendText
        {
            get => _sendText;
            set => SetProperty(ref _sendText, value);
        }

        public bool SendHex
        {
            get => _sendHex;
            set => SetProperty(ref _sendHex, value);
        }

        public bool SendAutoLine
        {
            get => _sendAutoLine;
            set => SetProperty(ref _sendAutoLine, value);
        }

        public bool ReceiveHex
        {
            get => _receiveHex;
            set => SetProperty(ref _receiveHex, value);
        }

        public bool ReceiveAutoScroll
        {
            get => _receiveAutoScroll;
            set => SetProperty(ref _receiveAutoScroll, value);
        }

        public bool IsPortOpen
        {
            get => _isPortOpen;
            set => SetProperty(ref _isPortOpen, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        private void RefreshPorts()
        {
            PortNames.Clear();
            foreach (string port in SerialPort.GetPortNames())
            {
                PortNames.Add(port);
            }

            if (PortNames.Count > 0 && string.IsNullOrEmpty(PortName))
            {
                PortName = PortNames[0];
            }
        }

        private void OpenPort()
        {
            if (string.IsNullOrEmpty(PortName))
            {
                AddLog("错误", "请选择串口", false);
                return;
            }

            var config = new SerialConfig
            {
                PortName = PortName,
                BaudRate = BaudRate,
                DataBits = DataBits,
                Parity = Parity,
                StopBits = StopBits,
                Encoding = Encoding,
                EndChar = EndChar,
                Timeout = Timeout,
                RetryCount = RetryCount
            };

            if (_serialPortService.Open(config))
            {
                IsPortOpen = true;
                StatusMessage = $"串口 {PortName} 已打开";
                AddLog("系统", $"串口 {PortName} 已打开，波特率: {BaudRate}", false);
            }
        }

        private void ClosePort()
        {
            _serialPortService.Close();
            IsPortOpen = false;
            StatusMessage = "串口已关闭";
            AddLog("系统", "串口已关闭", false);
        }

        private async void SendData()
        {
            if (string.IsNullOrWhiteSpace(SendText)) return;

            string data = SendText;
            string endChar = SendAutoLine ? EndChar : "";

            AddLog("发送", data, SendHex);

            bool success = await _serialPortService.SendDataAsync(data, SendHex, endChar, Timeout, RetryCount);
            if (success)
            {
                StatusMessage = "发送成功";
            }
            else
            {
                StatusMessage = "发送失败";
            }
        }

        private void OnDataReceived(string data)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                AddLog("接收", data, ReceiveHex);
                StatusMessage = "数据接收完成";
            });
        }

        private void OnError(string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                AddLog("错误", message, false);
                StatusMessage = message;
            });
        }

        private void AddLog(string type, string content, bool isHex)
        {
            if (isHex)
            {
                content = StringToHex(content);
            }

            ReceiveLogs.Add(new LogItem
            {
                Time = DateTime.Now,
                Type = type,
                Content = content,
                IsHex = isHex
            });

            if (ReceiveLogs.Count > 1000)
            {
                ReceiveLogs.RemoveAt(0);
            }
        }

        private void ClearLogs()
        {
            ReceiveLogs.Clear();
            AddLog("系统", "日志已清空", false);
        }

        private void SaveLogs()
        {
            try
            {
                string path = $"SerialLog_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                using (StreamWriter writer = new StreamWriter(path))
                {
                    foreach (var item in ReceiveLogs)
                    {
                        writer.WriteLine(item.DisplayText);
                    }
                }
                AddLog("系统", $"日志已保存到: {path}", false);
                StatusMessage = "日志保存成功";
            }
            catch (Exception ex)
            {
                AddLog("错误", $"保存日志失败: {ex.Message}", false);
                StatusMessage = "保存失败";
            }
        }

        private string StringToHex(string str)
        {
            byte[] bytes = System.Text.Encoding.GetEncoding(Encoding).GetBytes(str);
            return BitConverter.ToString(bytes).Replace("-", " ");
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object? parameter) => _execute();
    }
}