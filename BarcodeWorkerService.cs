// BarcodeWorkerService.cs

namespace scanner;

public class BarcodeWorkerService : BackgroundService
{
    private readonly ILogger<SerialPortManager> _logger;
    private SerialPortManager? _serialManager;

    public BarcodeWorkerService(ILogger<SerialPortManager> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("扫码枪服务启动");

        // 初始化串口管理器
        _serialManager = new SerialPortManager(_logger);

        // 订阅事件
        _serialManager.DataReceived += OnBarcodeDataReceived;
        _serialManager.StatusChanged += OnStatusChanged;

        // 尝试连接
        _serialManager.AutoConnect();

        // 保持服务运行
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    /// <summary>
    /// 处理扫码数据
    /// </summary>
    private void OnBarcodeDataReceived(ParsedData data)
    {
        try
        {
            _logger.LogInformation($"处理扫码数据: {data.RawText}");

            // 检查当前焦点窗口
            var focusInfo = KeyboardSimulator.GetFocusInfo();

            if (focusInfo.IsInputControl)
            {
                // 发送数据到输入框
                bool success = KeyboardSimulator.SendText(data.RawText, addEnter: false, addTab: false);

                if (success)
                {
                    _logger.LogInformation($"成功输入到 [{focusInfo.WindowTitle}]: {data.RawText}");
                }
                else
                {
                    _logger.LogWarning($"输入失败到 [{focusInfo.WindowTitle}]");
                }
            }
            else
            {
                _logger.LogInformation($"当前窗口不支持输入: {focusInfo.WindowTitle} ({focusInfo.WindowClassName})");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理扫码数据失败");
        }
    }

    /// <summary>
    /// 状态变化处理
    /// </summary>
    private void OnStatusChanged(string status)
    {
        _logger.LogInformation($"状态变化: {status}");
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("扫码枪服务停止");

        _serialManager?.Dispose();

        await base.StopAsync(cancellationToken);
    }
}