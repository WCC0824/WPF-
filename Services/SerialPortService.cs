using System;
using System.IO.Ports;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SerialAssistant.Services
{
    public class SerialPortService
    {
        private SerialPort? _serialPort;
        private readonly object _lock = new object();
        private byte[] _receiveBuffer = new byte[4096];
        private int _bufferLength = 0;
        private Action<string>? _dataReceivedCallback;
        private Action<string>? _errorCallback;

        public bool IsOpen => _serialPort?.IsOpen ?? false;

        public void SetCallbacks(Action<string> dataCallback, Action<string> errorCallback)
        {
            _dataReceivedCallback = dataCallback;
            _errorCallback = errorCallback;
        }

        public bool Open(Models.SerialConfig config)
        {
            lock (_lock)
            {
                if (_serialPort?.IsOpen ?? false)
                {
                    Close();
                }

                try
                {
                    _serialPort = new SerialPort
                    {
                        PortName = config.PortName,
                        BaudRate = config.BaudRate,
                        DataBits = config.DataBits,
                        Parity = ParseParity(config.Parity),
                        StopBits = ParseStopBits(config.StopBits),
                        Encoding = Encoding.GetEncoding(config.Encoding),
                        ReadTimeout = config.Timeout,
                        WriteTimeout = config.Timeout
                    };

                    _serialPort.DataReceived += SerialPort_DataReceived;
                    _serialPort.ErrorReceived += SerialPort_ErrorReceived;
                    _serialPort.Open();

                    return true;
                }
                catch (Exception ex)
                {
                    _errorCallback?.Invoke($"打开串口失败: {ex.Message}");
                    return false;
                }
            }
        }

        public void Close()
        {
            lock (_lock)
            {
                if (_serialPort != null)
                {
                    _serialPort.DataReceived -= SerialPort_DataReceived;
                    _serialPort.ErrorReceived -= SerialPort_ErrorReceived;

                    try
                    {
                        if (_serialPort.IsOpen)
                        {
                            _serialPort.Close();
                        }
                    }
                    catch (Exception ex)
                    {
                        _errorCallback?.Invoke($"关闭串口失败: {ex.Message}");
                    }
                    finally
                    {
                        _serialPort.Dispose();
                        _serialPort = null;
                    }
                }
            }
        }

        public async Task<bool> SendDataAsync(string data, bool isHex, string endChar, int timeout, int retryCount)
        {
            if (!IsOpen || _serialPort == null)
            {
                _errorCallback?.Invoke("串口未打开");
                return false;
            }

            byte[] bytesToSend;

            if (isHex)
            {
                bytesToSend = HexStringToBytes(data);
            }
            else
            {
                bytesToSend = _serialPort.Encoding.GetBytes(data);
            }

            if (!string.IsNullOrEmpty(endChar))
            {
                byte[] endBytes = _serialPort.Encoding.GetBytes(endChar);
                byte[] combined = new byte[bytesToSend.Length + endBytes.Length];
                Buffer.BlockCopy(bytesToSend, 0, combined, 0, bytesToSend.Length);
                Buffer.BlockCopy(endBytes, 0, combined, bytesToSend.Length, endBytes.Length);
                bytesToSend = combined;
            }

            return await SendWithRetryAsync(bytesToSend, timeout, retryCount);
        }

        private async Task<bool> SendWithRetryAsync(byte[] data, int timeout, int retryCount)
        {
            for (int i = 0; i < retryCount; i++)
            {
                try
                {
                    await Task.Run(() =>
                    {
                        lock (_lock)
                        {
                            if (_serialPort != null && _serialPort.IsOpen)
                            {
                                _serialPort.WriteTimeout = timeout;
                                _serialPort.Write(data, 0, data.Length);
                            }
                        }
                    });
                    return true;
                }
                catch (TimeoutException)
                {
                    _errorCallback?.Invoke($"发送超时 (重试 {i + 1}/{retryCount})");
                }
                catch (Exception ex)
                {
                    _errorCallback?.Invoke($"发送失败 (重试 {i + 1}/{retryCount}): {ex.Message}");
                }

                if (i < retryCount - 1)
                {
                    await Task.Delay(100);
                }
            }

            return false;
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (_serialPort == null) return;

            try
            {
                int bytesRead = _serialPort.Read(_receiveBuffer, _bufferLength, _receiveBuffer.Length - _bufferLength);
                _bufferLength += bytesRead;

                ProcessBuffer();
            }
            catch (Exception ex)
            {
                _errorCallback?.Invoke($"接收数据异常: {ex.Message}");
            }
        }

        private void ProcessBuffer()
        {
            if (_bufferLength == 0 || _serialPort == null) return;

            string endChar = "\r\n";
            byte[] endBytes = _serialPort.Encoding.GetBytes(endChar);
            int endLength = endBytes.Length;

            while (_bufferLength >= endLength)
            {
                int endIndex = FindEndMarker(_receiveBuffer, _bufferLength, endBytes);

                if (endIndex >= 0)
                {
                    byte[] frame = new byte[endIndex + endLength];
                    Buffer.BlockCopy(_receiveBuffer, 0, frame, 0, frame.Length);
                    string data = _serialPort.Encoding.GetString(frame);
                    _dataReceivedCallback?.Invoke(data);

                    _bufferLength -= frame.Length;
                    if (_bufferLength > 0)
                    {
                        Buffer.BlockCopy(_receiveBuffer, frame.Length, _receiveBuffer, 0, _bufferLength);
                    }
                }
                else
                {
                    break;
                }
            }
        }

        private int FindEndMarker(byte[] buffer, int length, byte[] marker)
        {
            for (int i = 0; i <= length - marker.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < marker.Length; j++)
                {
                    if (buffer[i + j] != marker[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return i;
            }
            return -1;
        }

        private void SerialPort_ErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            _errorCallback?.Invoke($"串口错误: {e.EventType}");
        }

        private Parity ParseParity(string parity)
        {
            return parity switch
            {
                "Odd" => Parity.Odd,
                "Even" => Parity.Even,
                "Mark" => Parity.Mark,
                "Space" => Parity.Space,
                _ => Parity.None
            };
        }

        private StopBits ParseStopBits(string stopBits)
        {
            return stopBits switch
            {
                "Two" => StopBits.Two,
                "OnePointFive" => StopBits.OnePointFive,
                _ => StopBits.One
            };
        }

        private byte[] HexStringToBytes(string hex)
        {
            hex = hex.Replace(" ", "").Replace("\r", "").Replace("\n", "");
            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }
    }
}