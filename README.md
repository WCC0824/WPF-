# WPF串口调试助手

基于 MVVM 模式开发的上位机串口调试工具，功能对标商业串口助手。

## 技术栈

- **语言**: C# 12.0
- **框架**: .NET 8.0 / WPF
- **设计模式**: MVVM (Model-View-ViewModel)
- **串口通信**: System.IO.Ports.SerialPort

## 功能特性

- ✅ 串口参数配置（端口、波特率、数据位、校验位、停止位、编码）
- ✅ 支持 ASCII / 十六进制收发
- ✅ 粘包处理算法（缓存 + 结束符拆分）
- ✅ 超时重试机制（Task.Delay + CancellationToken）
- ✅ 日志动态显示（带时间戳和类型区分）
- ✅ 日志保存功能
- ✅ 自动换行、自动滚动

## 项目结构

```
SerialAssistant/
├── App.xaml / App.xaml.cs          # 应用程序入口
├── MainWindow.xaml / MainWindow.xaml.cs  # 主窗口
├── Models/
│   ├── SerialConfig.cs             # 串口配置模型
│   └── LogItem.cs                  # 日志数据模型
├── Common/
│   └── ObservableObject.cs         # INotifyPropertyChanged基类
├── Services/
│   └── SerialPortService.cs        # 串口服务（核心通信逻辑）
└── ViewModels/
    ├── MainViewModel.cs            # 主视图模型
    └── Converters.cs               # WPF绑定转换器
```

## 快速开始

### 环境要求

- .NET 8.0 SDK 或更高版本
- Windows 10 / Windows 11（64位）

### 运行方式

```bash
# 克隆项目
git clone https://github.com/yourusername/SerialAssistant.git
cd SerialAssistant

# 开发模式运行
dotnet run

# 发布生产版本
dotnet publish -c Release -o publish
```

### 使用说明

1. **选择串口**: 在下拉框中选择可用的串口设备
2. **配置参数**: 设置波特率、数据位、校验位等参数
3. **打开串口**: 点击"打开"按钮建立连接
4. **发送数据**: 在发送区输入数据，点击"发送"按钮
5. **查看接收**: 接收的数据会显示在接收区

## 核心实现

### 粘包处理

```csharp
// 使用缓存 + 结束符拆分策略
private void ProcessBuffer()
{
    // 查找结束符位置
    int endIndex = FindEndMarker(_receiveBuffer, _bufferLength, endBytes);
    
    if (endIndex >= 0)
    {
        // 提取完整帧数据
        byte[] frame = new byte[endIndex + endLength];
        Buffer.BlockCopy(_receiveBuffer, 0, frame, 0, frame.Length);
        
        // 回调通知上层
        _dataReceivedCallback?.Invoke(data);
        
        // 更新缓存
        _bufferLength -= frame.Length;
        Buffer.BlockCopy(_receiveBuffer, frame.Length, _receiveBuffer, 0, _bufferLength);
    }
}
```

### 超时重试

```csharp
// 使用 Task.Delay + CancellationToken 实现
private async Task<bool> SendWithRetryAsync(byte[] data, int timeout, int retryCount)
{
    for (int i = 0; i < retryCount; i++)
    {
        try
        {
            await Task.Run(() => 
            {
                _serialPort.WriteTimeout = timeout;
                _serialPort.Write(data, 0, data.Length);
            });
            return true;
        }
        catch (TimeoutException)
        {
            _errorCallback?.Invoke($"发送超时 (重试 {i + 1}/{retryCount})");
            if (i < retryCount - 1) await Task.Delay(100);
        }
    }
    return false;
}
```

