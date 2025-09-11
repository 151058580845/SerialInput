// SerialPortManager.cs

using System.IO.Ports;
using System.Management;
using System.Text;

namespace scanner;

public class SerialPortManager : IDisposable
{
    private SerialPort? _serialPort;
    private readonly ILogger<SerialPortManager> _logger;
    private readonly Timer _reconnectTimer;
    private bool _isDisposed = false;
    private readonly List<byte> _buffer = new();
    private readonly object _bufferLock = new();

    public event Action<ParsedData>? DataReceived;
    public event Action<string>? StatusChanged;
    private readonly IConfiguration _config;

    public bool IsConnected => _serialPort?.IsOpen == true;

    public SerialPortManager(ILogger<SerialPortManager> logger, IConfiguration? config = null)
    {
        _logger = logger;
        _config = config ?? new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
            .Build();
        _reconnectTimer = new Timer(TryReconnect, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// 自动或手动连接扫码枪
    /// </summary>
    public bool AutoConnect()
    {
        try
        {
            // 先检查配置文件是否指定了端口
            var manualPort = _config["SerialPort:PortName"];
            if (!string.IsNullOrWhiteSpace(manualPort))
            {
                _logger.LogInformation($"检测到配置的串口: {manualPort}，尝试连接...");
                if (ConnectToPort(manualPort))
                {
                    StatusChanged?.Invoke($"已连接到配置的串口: {manualPort}");
                    return true;
                }
                else
                {
                    _logger.LogWarning($"配置的串口 {manualPort} 连接失败，尝试自动搜索...");
                }
            }

            // 自动搜索扫码枪
            var scannerPort = FindScannerPort();
            if (!string.IsNullOrEmpty(scannerPort))
            {
                if (ConnectToPort(scannerPort))
                {
                    StatusChanged?.Invoke($"已连接到扫码枪: {scannerPort}");
                    return true;
                }
            }

            // 如果没找到特定扫码枪，尝试所有可用串口
            var availablePorts = SerialPort.GetPortNames();
            foreach (string port in availablePorts)
            {
                if (ConnectToPort(port))
                {
                    StatusChanged?.Invoke($"已连接到串口: {port}");
                    return true;
                }
            }

            StatusChanged?.Invoke("未找到可用的串口设备");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "自动连接失败");
            StatusChanged?.Invoke($"连接失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 查找扫码枪串口
    /// </summary>
    private string FindScannerPort()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_PnPEntity WHERE Caption LIKE '%COM%'");

            foreach (ManagementObject obj in searcher.Get())
            {
                string caption = obj["Caption"]?.ToString() ?? "";
                string deviceId = obj["DeviceID"]?.ToString() ?? "";

                // 扫码枪厂商关键词
                var scannerKeywords = new[]
                {
                    "scanner", "barcode", "honeywell", "symbol", "datalogic",
                    "zebra", "code", "reader", "scan"
                };

                // 厂商VID
                var scannerVIDs = new[]
                {
                    "VID_05E0", // Symbol/Zebra
                    "VID_0C2E", // Honeywell
                    "VID_05F9", // Datalogic
                    "VID_1234"  // 其他常见VID
                };

                bool isScanner = scannerKeywords.Any(keyword =>
                                     caption.ToLower().Contains(keyword)) ||
                                 scannerVIDs.Any(vid => deviceId.Contains(vid));

                if (isScanner)
                {
                    var match = System.Text.RegularExpressions.Regex.Match(caption, @"COM(\d+)");
                    if (match.Success)
                    {
                        string portName = match.Value;
                        _logger.LogInformation($"找到扫码枪: {caption} -> {portName}");
                        return portName;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查找扫码枪失败");
        }

        return "";
    }

    /// <summary>
    /// 连接到指定串口
    /// </summary>
    private bool ConnectToPort(string portName)
    {
        try
        {
            Disconnect();

            _serialPort = new SerialPort(portName)
            {
                BaudRate = 9600,
                DataBits = 8,
                Parity = Parity.None,
                StopBits = StopBits.One,
                Handshake = Handshake.None,
                Encoding = Encoding.UTF8,
                ReadTimeout = 1000,
                WriteTimeout = 1000
            };

            _serialPort.DataReceived += OnDataReceived;
            _serialPort.Open();

            _logger.LogInformation($"成功连接到串口: {portName}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"连接串口 {portName} 失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 串口数据接收处理
    /// </summary>
    private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        try
        {
            if (_serialPort?.IsOpen != true)
                return;

            lock (_bufferLock)
            {
                int bytesToRead = _serialPort.BytesToRead;
                if (bytesToRead > 0)
                {
                    byte[] tempBuffer = new byte[bytesToRead];
                    int bytesRead = _serialPort.Read(tempBuffer, 0, bytesToRead);

                    for (int i = 0; i < bytesRead; i++)
                    {
                        _buffer.Add(tempBuffer[i]);

                        // 检查数据包结束标志（通常是 \r\n 或单独的 \r 或 \n）
                        if (IsPacketComplete(_buffer))
                        {
                            ProcessCompletePacket(_buffer.ToArray());
                            _buffer.Clear();
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理串口数据失败");
        }
    }

    /// <summary>
    /// 检查数据包是否完整
    /// </summary>
    private bool IsPacketComplete(List<byte> buffer)
    {
        if (buffer.Count == 0)
            return false;

        // 检查常见的结束符
        byte lastByte = buffer[buffer.Count - 1];

        // 单独的回车或换行
        if (lastByte == 0x0D || lastByte == 0x0A)
            return true;

        // 检查 \r\n 组合
        if (buffer.Count >= 2 &&
            buffer[buffer.Count - 2] == 0x0D &&
            buffer[buffer.Count - 1] == 0x0A)
            return true;

        // 检查超时（如果缓冲区有数据但长时间没有新数据）
        // 这里可以添加超时逻辑

        return false;
    }

    /// <summary>
    /// 处理完整数据包
    /// </summary>
    private void ProcessCompletePacket(byte[] packet)
    {
        try
        {
            _logger.LogInformation($"收到扫码数据: {packet}");
            var parsedData = SerialDataParser.ParseSerialData(packet);

            _logger.LogInformation($"收到扫码数据: {parsedData.RawText}");

            DataReceived?.Invoke(parsedData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理数据包失败");
        }
    }

    /// <summary>
    /// 断开连接
    /// </summary>
    public void Disconnect()
    {
        try
        {
            if (_serialPort?.IsOpen == true)
            {
                _serialPort.Close();
            }
            _serialPort?.Dispose();
            _serialPort = null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "断开串口连接失败");
        }
    }

    /// <summary>
    /// 重连定时器回调
    /// </summary>
    private void TryReconnect(object? state)
    {
        if (!IsConnected && !_isDisposed)
        {
            _logger.LogInformation("尝试重新连接串口...");
            AutoConnect();
        }
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            _reconnectTimer?.Dispose();
            Disconnect();
        }
    }
}