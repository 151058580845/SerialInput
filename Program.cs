using System.Diagnostics;
using System.Runtime.InteropServices;
using SerialInput;

#if WINDOWS
// Win32 API - 隐藏控制台窗口
[DllImport("kernel32.dll")]
static extern IntPtr GetConsoleWindow();

[DllImport("user32.dll")]
static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

const int SW_HIDE = 0;
#endif
Console.OutputEncoding = System.Text.Encoding.UTF8;
// 确保只运行一个实例
using var mutex = new Mutex(true, "SerialInputMutex", out bool createdNew);
if (!createdNew)
{
    return; // 已有实例在运行
}

#if WINDOWS
// 隐藏控制台窗口
var consoleWindow = GetConsoleWindow();
if (consoleWindow != IntPtr.Zero)
{
    ShowWindow(consoleWindow, SW_HIDE);
}
#endif

// 处理命令行参数
if (args.Length > 0)
{
    await HandleCommandLineArgs(args);
    return;
}

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddLogging(configure =>
{
    configure.ClearProviders();
    configure.AddConsole(); // 控制台输出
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
        string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
        string appName = "SerialInput";

#if WINDOWS
        // Windows: 使用注册表设置开机自启
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);

        if (key != null)
        {
            key.SetValue(appName, $"\"{exePath}\"");
            WriteLog("Windows 开机自启设置成功");
            Console.WriteLine("Windows 开机自启设置成功！");
        }
#elif OSX
        // macOS: 使用 LaunchAgents 设置开机自启
        string launchAgentsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Personal),
            "Library", "LaunchAgents");
        
        Directory.CreateDirectory(launchAgentsDir);
        
        string plistFile = Path.Combine(launchAgentsDir, $"com.{appName.ToLower()}.plist");
        
        string plistContent = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist PUBLIC ""-//Apple//DTD PLIST 1.0//EN"" ""http://www.apple.com/DTDs/PropertyList-1.0.dtd"">
<plist version=""1.0"">
<dict>
    <key>Label</key>
    <string>com.{appName.ToLower()}</string>
    <key>ProgramArguments</key>
    <array>
        <string>{exePath}</string>
    </array>
    <key>RunAtLoad</key>
    <true/>
    <key>KeepAlive</key>
    <true/>
    <key>StandardOutPath</key>
    <string>/tmp/{appName.ToLower()}.log</string>
    <key>StandardErrorPath</key>
    <string>/tmp/{appName.ToLower()}.err</string>
</dict>
</plist>";
        
        File.WriteAllText(plistFile, plistContent);
        
        // 加载 launchd 服务
        try
        {
            var loadProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "launchctl",
                Arguments = $"load \"{plistFile}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            });
            loadProcess?.WaitForExit();
        }
        catch { }
        
        WriteLog("macOS 开机自启设置成功");
        Console.WriteLine("macOS 开机自启设置成功！");
#else
        // Linux: 支持多种方式设置开机自启
        bool success = false;
        
        // 方法1: 尝试使用 systemd 用户服务 (推荐)
        if (InstallSystemdUserService(exePath, appName))
        {
            success = true;
            WriteLog("Linux systemd 用户服务设置成功");
            Console.WriteLine("Linux systemd 用户服务设置成功！");
        }
        
        // 方法2: 如果 systemd 不可用，使用 .desktop 文件
        if (!success)
        {
            string autostartDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Personal),
                ".config", "autostart");

            Directory.CreateDirectory(autostartDir);

            string desktopFile = Path.Combine(autostartDir, $"{appName}.desktop");

            string desktopContent =
                "[Desktop Entry]\n" +
                "Type=Application\n" +
                $"Name={appName}\n" +
                $"Exec=\"{exePath}\"\n" +
                "Terminal=false\n" +
                "X-GNOME-Autostart-enabled=true\n";

            File.WriteAllText(desktopFile, desktopContent);

            // 确保可执行权限
            try
            {
                var chmodProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = "chmod",
                    Arguments = $"+x \"{desktopFile}\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                });
                chmodProcess?.WaitForExit();
            }
            catch { }

            WriteLog("Linux .desktop 开机自启设置成功");
            Console.WriteLine("Linux .desktop 开机自启设置成功！");
        }
#endif
    }
    catch (Exception ex)
    {
        WriteLog($"设置开机自启失败: {ex.Message}");
        Console.WriteLine($"设置失败: {ex.Message}");
    }
}

#if !WINDOWS && !OSX
static bool InstallSystemdUserService(string exePath, string appName)
{
    try
    {
        // 检查 systemd 是否可用
        var checkSystemd = Process.Start(new ProcessStartInfo
        {
            FileName = "systemctl",
            Arguments = "--user --version",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        });
        checkSystemd?.WaitForExit();
        
        if (checkSystemd?.ExitCode != 0)
        {
            return false;
        }
        
        string systemdUserDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Personal),
            ".config", "systemd", "user");
        
        Directory.CreateDirectory(systemdUserDir);
        
        string serviceFile = Path.Combine(systemdUserDir, $"{appName.ToLower()}.service");
        
        string serviceContent = $@"[Unit]
Description=Serial Input Service
Documentation=Serial communication service for clipboard and keyboard input
After=graphical.target
Wants=graphical.target

[Service]
Type=simple
Restart=always
RestartSec=5
ExecStart={exePath}
WorkingDirectory={Path.GetDirectoryName(exePath)}
Environment=DOTNET_ENVIRONMENT=Production
Environment=DISPLAY=:0

[Install]
WantedBy=default.target
";
        
        File.WriteAllText(serviceFile, serviceContent);
        
        // 重载 systemd 配置
        var reloadProcess = Process.Start(new ProcessStartInfo
        {
            FileName = "systemctl",
            Arguments = "--user daemon-reload",
            RedirectStandardOutput = true,
            UseShellExecute = false
        });
        reloadProcess?.WaitForExit();
        
        // 启用服务
        var enableProcess = Process.Start(new ProcessStartInfo
        {
            FileName = "systemctl",
            Arguments = $"--user enable {appName.ToLower()}.service",
            RedirectStandardOutput = true,
            UseShellExecute = false
        });
        enableProcess?.WaitForExit();
        
        // 启动服务
        var startProcess = Process.Start(new ProcessStartInfo
        {
            FileName = "systemctl",
            Arguments = $"--user start {appName.ToLower()}.service",
            RedirectStandardOutput = true,
            UseShellExecute = false
        });
        startProcess?.WaitForExit();
        
        // 启用 linger（允许用户服务在没有登录会话时运行）
        try
        {
            var lingerProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "loginctl",
                Arguments = "enable-linger",
                RedirectStandardOutput = true,
                UseShellExecute = false
            });
            lingerProcess?.WaitForExit();
        }
        catch { }
        
        return true;
    }
    catch
    {
        return false;
    }
}
#endif

static void UninstallAutoStart()
{
    try
    {
        string appName = "SerialInput";
        bool removed = false;

#if WINDOWS
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);

        if (key?.GetValue(appName) != null)
        {
            key.DeleteValue(appName);
            WriteLog("Windows 已移除开机自启");
            Console.WriteLine("Windows 开机自启已移除！");
            removed = true;
        }
#elif OSX
        string plistFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Personal),
            "Library", "LaunchAgents", $"com.{appName.ToLower()}.plist");
        
        if (File.Exists(plistFile))
        {
            // 卸载 launchd 服务
            try
            {
                var unloadProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = "launchctl",
                    Arguments = $"unload \"{plistFile}\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                });
                unloadProcess?.WaitForExit();
            }
            catch { }
            
            File.Delete(plistFile);
            WriteLog("macOS 已移除开机自启");
            Console.WriteLine("macOS 开机自启已移除！");
            removed = true;
        }
#else
        // Linux: 尝试移除 systemd 用户服务
        string serviceFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Personal),
            ".config", "systemd", "user", $"{appName.ToLower()}.service");
        
        if (File.Exists(serviceFile))
        {
            try
            {
                // 停止服务
                var stopProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = "systemctl",
                    Arguments = $"--user stop {appName.ToLower()}.service",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                });
                stopProcess?.WaitForExit();
                
                // 禁用服务
                var disableProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = "systemctl",
                    Arguments = $"--user disable {appName.ToLower()}.service",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                });
                disableProcess?.WaitForExit();
                
                File.Delete(serviceFile);
                
                // 重载 systemd 配置
                var reloadProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = "systemctl",
                    Arguments = "--user daemon-reload",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                });
                reloadProcess?.WaitForExit();
                
                WriteLog("Linux systemd 用户服务已移除");
                Console.WriteLine("Linux systemd 用户服务已移除！");
                removed = true;
            }
            catch { }
        }
        
        // 移除 .desktop 文件
        string desktopFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Personal),
            ".config", "autostart", $"{appName}.desktop");
        
        if (File.Exists(desktopFile))
        {
            File.Delete(desktopFile);
            WriteLog("Linux .desktop 开机自启已移除");
            Console.WriteLine("Linux .desktop 开机自启已移除！");
            removed = true;
        }
#endif

        if (!removed)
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
        string appName = "SerialInput";
        bool isAutoStart = false;
        string autoStartMethod = "无";

#if WINDOWS
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");

        isAutoStart = key?.GetValue(appName) != null;
        if (isAutoStart) autoStartMethod = "Windows 注册表";
#elif OSX
        string plistFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Personal),
            "Library", "LaunchAgents", $"com.{appName.ToLower()}.plist");
        
        isAutoStart = File.Exists(plistFile);
        if (isAutoStart) autoStartMethod = "macOS LaunchAgents";
#else
        // 检查 systemd 用户服务
        string serviceFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Personal),
            ".config", "systemd", "user", $"{appName.ToLower()}.service");
        
        if (File.Exists(serviceFile))
        {
            isAutoStart = true;
            autoStartMethod = "Linux systemd 用户服务";
        }
        else
        {
            // 检查 .desktop 文件
            string desktopFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Personal),
                ".config", "autostart", $"{appName}.desktop");
            
            if (File.Exists(desktopFile))
            {
                isAutoStart = true;
                autoStartMethod = "Linux .desktop 文件";
            }
        }
#endif

        bool isRunning = Process.GetProcessesByName(appName).Length > 0 || 
                        Process.GetProcessesByName("SerialInput").Length > 0;

        Console.WriteLine($"开机自启: {(isAutoStart ? "已启用" : "未启用")} ({autoStartMethod})");
        Console.WriteLine($"运行状态: {(isRunning ? "正在运行" : "未运行")}");
        
        // 显示串口信息
        var ports = System.IO.Ports.SerialPort.GetPortNames();
        Console.WriteLine($"可用串口: {(ports.Length > 0 ? string.Join(", ", ports) : "无")}");

        WriteLog($"状态检查 - 开机自启: {isAutoStart} ({autoStartMethod}), 运行中: {isRunning}, 可用串口: {ports.Length}");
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
            "SerialInput");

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