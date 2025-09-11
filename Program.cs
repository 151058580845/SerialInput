// Program.cs
using scanner;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Win32 API - 隐藏控制台窗口
[DllImport("kernel32.dll")]
static extern IntPtr GetConsoleWindow();

[DllImport("user32.dll")]
static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

const int SW_HIDE = 0;

// 确保只运行一个实例
using var mutex = new Mutex(true, "ScannerServiceMutex", out bool createdNew);
if (!createdNew)
{
    return; // 已有实例在运行
}

// 隐藏控制台窗口
var consoleWindow = GetConsoleWindow();
if (consoleWindow != IntPtr.Zero)
{
    ShowWindow(consoleWindow, SW_HIDE);
}

// 处理命令行参数
if (args.Length > 0)
{
    await HandleCommandLineArgs(args);
    return;
}

var builder = Host.CreateApplicationBuilder(args);

// 移除Windows服务配置，改为普通后台应用
// builder.Services.AddWindowsService(option =>
// {
//     option.ServiceName = "ScannerService";
// });

builder.Services.AddLogging(configure =>
{
    configure.ClearProviders();
    configure.AddProvider(new FileLoggerProvider()); // 添加文件日志
});

builder.Services.AddHostedService<BarcodeWorkerService>();
builder.Services.AddSingleton<SerialPortManager>();

var host = builder.Build();

// 设置程序退出处理
Console.CancelKeyPress += (s, e) =>
{
    e.Cancel = true;
    host.StopAsync().Wait();
};

AppDomain.CurrentDomain.ProcessExit += (s, e) =>
{
    host.StopAsync().Wait();
};

await host.RunAsync();

// 命令行参数处理方法
static async Task HandleCommandLineArgs(string[] args)
{
    string command = args[0].ToLower();

    switch (command)
    {
        case "--install":
        case "/install":
            InstallAutoStart();
            break;
        case "--uninstall":
        case "/uninstall":
            UninstallAutoStart();
            break;
        case "--status":
        case "/status":
            CheckStatus();
            break;
        default:
            WriteLog($"未知命令: {command}");
            break;
    }

    await Task.Delay(2000); // 等待操作完成
}

static void InstallAutoStart()
{
    try
    {
        string exePath = Environment.ProcessPath ?? "";
        string appName = "ScannerService";

        // 注册表方式设置开机自启
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);

        if (key != null)
        {
            key.SetValue(appName, $"\"{exePath}\"");
            WriteLog("开机自启设置成功");
            Console.WriteLine("开机自启设置成功！");
        }
    }
    catch (Exception ex)
    {
        WriteLog($"设置开机自启失败: {ex.Message}");
        Console.WriteLine($"设置失败: {ex.Message}");
    }
}

static void UninstallAutoStart()
{
    try
    {
        string appName = "ScannerService";

        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);

        if (key?.GetValue(appName) != null)
        {
            key.DeleteValue(appName);
            WriteLog("已移除开机自启");
            Console.WriteLine("开机自启已移除！");
        }
        else
        {
            Console.WriteLine("未找到开机自启项");
        }
    }
    catch (Exception ex)
    {
        WriteLog($"移除开机自启失败: {ex.Message}");
        Console.WriteLine($"移除失败: {ex.Message}");
    }
}

static void CheckStatus()
{
    try
    {
        string appName = "ScannerService";

        // 检查开机自启
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");

        bool isAutoStart = key?.GetValue(appName) != null;

        // 检查是否正在运行
        bool isRunning = Process.GetProcessesByName("scanner").Length > 1;

        Console.WriteLine($"开机自启: {(isAutoStart ? "已启用" : "未启用")}");
        Console.WriteLine($"运行状态: {(isRunning ? "正在运行" : "未运行")}");

        WriteLog($"状态检查 - 开机自启: {isAutoStart}, 运行中: {isRunning}");
    }
    catch (Exception ex)
    {
        WriteLog($"状态检查失败: {ex.Message}");
        Console.WriteLine($"状态检查失败: {ex.Message}");
    }
}

static void WriteLog(string message)
{
    try
    {
        string logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ScannerService");

        Directory.CreateDirectory(logPath);

        string logFile = Path.Combine(logPath, $"scanner_{DateTime.Now:yyyyMMdd}.log");
        string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\r\n";

        File.AppendAllText(logFile, logEntry);
    }
    catch
    {
        // 忽略日志写入错误
    }
}
