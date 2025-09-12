// SerialPortManager.cs
using System.IO.Ports;
using System.Text;
using System.Diagnostics;
#if WINDOWS
using System.Management;
#endif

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
        _config = config ?? new ConfigurationBuilder().AddJsonFile("appsettings.json", optional: true).Build();
        _reconnectTimer = new Timer(TryReconnect, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));
    }

    public bool AutoConnect()
    {
        try
        {
            var manualPort = _config["SerialPort:PortName"];
            if (!string.IsNullOrWhiteSpace(manualPort) && ConnectToPort(manualPort))
            {
                StatusChanged?.Invoke($"已连接到配置的串口: {manualPort}");
                return true;
            }

#if WINDOWS
            var scannerPort = FindScannerPortWindows();
#else
            var scannerPort = FindScannerPortLinux();
#endif
            if (!string.IsNullOrEmpty(scannerPort) && ConnectToPort(scannerPort))
            {
                StatusChanged?.Invoke($"已连接到扫码枪: {scannerPort}");
                return true;
            }

            foreach (string port in SerialPort.GetPortNames())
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
            return false;
        }
    }

#if WINDOWS
    private string FindScannerPortWindows()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE Caption LIKE '%COM%'");
            foreach (ManagementObject obj in searcher.Get())
            {
                string caption = obj["Caption"]?.ToString() ?? "";
                if (caption.ToLower().Contains("scanner") || caption.ToLower().Contains("barcode"))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(caption, @"COM(\d+)");
                    if (match.Success) return match.Value;
                }
            }
        }
        catch { }
        return "";
    }
#else
    private string FindScannerPortLinux()
    {
        try
        {
            // var ports = Directory.GetFiles("/dev/", "ttyUSB*").Concat(Directory.GetFiles("/dev/", "ttyACM*"));
            var ports = Directory.GetFiles("/dev/", "ttyUSB*")
                .Concat(Directory.GetFiles("/dev/", "ttyACM*"))
                .ToList();
            Console.WriteLine("检测到串口设备: " + string.Join(", ", ports));
            return ports.FirstOrDefault() ?? "";
        }
        catch { return ""; }
    }
#endif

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
                Encoding = Encoding.UTF8,
                ReadTimeout = 1000,
                WriteTimeout = 1000
            };
            _serialPort.DataReceived += OnDataReceived;
            _serialPort.Open();
            return true;
        }
        catch { return false; }
    }

    private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        lock (_bufferLock)
        {
            int bytesToRead = _serialPort?.BytesToRead ?? 0;
            if (bytesToRead > 0)
            {
                byte[] tempBuffer = new byte[bytesToRead];
                _serialPort?.Read(tempBuffer, 0, bytesToRead);
                _buffer.AddRange(tempBuffer);
                if (IsPacketComplete(_buffer))
                {
                    ProcessCompletePacket(_buffer.ToArray());
                    _buffer.Clear();
                }
            }
        }
    }

    private bool IsPacketComplete(List<byte> buffer)
    {
        if (buffer.Count == 0) return false;
        byte lastByte = buffer[^1];
        return lastByte == 0x0D || lastByte == 0x0A;
    }

    private void ProcessCompletePacket(byte[] packet)
    {
        var parsedData = SerialDataParser.ParseSerialData(packet);
        DataReceived?.Invoke(parsedData);
    }

    public void Disconnect()
    {
        if (_serialPort?.IsOpen == true) _serialPort.Close();
        _serialPort?.Dispose();
        _serialPort = null;
    }

    private void TryReconnect(object? state)
    {
        if (!IsConnected && !_isDisposed) AutoConnect();
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            _reconnectTimer.Dispose();
            Disconnect();
        }
    }
}