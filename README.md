# SerialInput - 串口数据输入工具

一个跨平台的串口数据采集和自动输入工具，支持扫码枪、电子秤等串口设备。

## 主要功能

- ✅ **多串口支持** - 同时管理多个串口设备
- ✅ **自动连接** - 自动扫描并连接所有可用串口
- ✅ **自动重连** - 串口断开后自动尝试重新连接
- ✅ **多种输出方式**
  - 剪贴板粘贴
  - 模拟键盘输入
  - MQTT 发送
  - HTTP 发送（可扩展）
- ✅ **跨平台自启动** - 支持 Windows、Linux、macOS 开机自启动
- ✅ **数据解析** - 支持多种串口数据协议
- ✅ **日志记录** - 详细的操作日志

## 新增功能

### 1. 自动连接功能 (AutoConnect)

在 `appsettings.json` 中配置 `AutoConnect` 标识：

```json
{
  "BarcodeService": {
    "AutoConnect": true,
    ...
  }
}
```

**行为说明：**

- **`AutoConnect: true`**: 自动扫描并连接电脑上的所有串口，使用默认配置（剪贴板模式）
- **`AutoConnect: false`**: 使用 `Conn` 配置中指定的串口
- **无配置时**: 如果 `Conn` 为空，自动回退到扫描所有串口

### 2. 跨平台自启动功能

支持在 Windows、Linux、macOS 上一键设置开机自启动。

#### Windows

```bash
# 安装自启动
SerialInput.exe --install

# 查看状态
SerialInput.exe --status

# 卸载自启动
SerialInput.exe --uninstall
```

或使用批处理脚本：
```bash
install.bat
status.bat
uninstall.bat
```

#### Linux

```bash
# 方式1: 使用安装脚本（推荐）
chmod +x install.sh
./install.sh

# 方式2: 使用程序命令
./SerialInput --install

# 查看状态
./status.sh
# 或
./SerialInput --status

# 卸载
./uninstall.sh
# 或
./SerialInput --uninstall
```

**Linux 支持两种自启动方式：**

1. **systemd 用户服务**（推荐）
   - 支持日志管理
   - 自动重启
   - 可跨用户会话运行（启用 linger）

2. **.desktop 自启动文件**（兼容模式）
   - 适用于不支持 systemd 的系统
   - 仅在用户登录后启动

#### macOS

```bash
# 安装自启动
./SerialInput --install

# 查看状态
./SerialInput --status

# 卸载自启动
./SerialInput --uninstall
```

macOS 使用 LaunchAgents 实现自启动，支持自动重启和日志记录。

## 配置说明

### 基础配置

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  },
  "BarcodeService": {
    "AutoConnect": true,              // 是否自动连接所有串口
    "AutoStartEnabled": true,          // 是否启用自动启动
    "AutoInputEnabled": true,          // 是否启用自动输入
    "AddEnterAfterInput": false,       // 输入后是否添加回车
    "AddTabAfterInput": false,         // 输入后是否添加Tab
    "InputDelay": 100                  // 输入延迟（毫秒）
  },
  "Conn": [
    {
      "Type": 1,                       // 1:剪贴板 2:键盘输入 3:MQTT 4:HTTP
      "PortName": "COM9",              // 串口名称
      "Name": "scanner",               // 设备名称
      "BaudRate": 9600,                // 波特率
      "DataBits": 8,                   // 数据位
      "StopBits": 1,                   // 停止位
      "Parity": "None",                // 校验位
      "ReadTimeout": 300,              // 读超时
      "WriteTimeout": 300,             // 写超时
      "Encoding": "utf-8"              // 编码格式
    }
  ]
}
```

### 自动连接模式

当 `AutoConnect: true` 或 `Conn` 为空时，程序会：

1. 自动扫描系统中所有可用的串口
2. 使用默认配置连接每个串口：
   - Type: 1 (剪贴板输入)
   - BaudRate: 9600
   - DataBits: 8
   - StopBits: 1
   - Parity: None
   - Encoding: UTF-8

## 使用场景

### 场景1: 简单扫码枪使用

只需启用自动连接，无需配置：

```json
{
  "BarcodeService": {
    "AutoConnect": true
  },
  "Conn": []
}
```

程序会自动找到扫码枪并将扫描结果复制到剪贴板。

### 场景2: 多设备精确控制

配置多个串口设备，不同的输出方式：

```json
{
  "BarcodeService": {
    "AutoConnect": false
  },
  "Conn": [
    {
      "Type": 1,
      "PortName": "COM3",
      "Name": "扫码枪",
      "BaudRate": 9600
    },
    {
      "Type": 2,
      "PortName": "COM5",
      "Name": "RFID读卡器",
      "BaudRate": 115200
    }
  ]
}
```

## 系统要求

- **Windows**: Windows 10 或更高版本
- **Linux**: 
  - 支持 systemd 的发行版（推荐）
  - 或任何支持 XDG autostart 的桌面环境
  - 需要 dialout 组权限访问串口
- **macOS**: macOS 10.15 或更高版本
- **.NET**: .NET 9.0 Runtime

## Linux 串口权限

在 Linux 上，需要将用户添加到 dialout 组以访问串口：

```bash
sudo usermod -a -G dialout $USER
```

重新登录后生效。

## 日志位置

- **Windows**: `%APPDATA%\SerialInput\`
- **Linux**: `~/.local/share/SerialInput/` 或 `journalctl --user -u serialinput.service`
- **macOS**: `~/Library/Application Support/SerialInput/` 或 `/tmp/serialinput.log`

## 故障排查

### 1. 串口无法打开

- 检查串口是否被其他程序占用
- 检查用户是否有串口访问权限（Linux: dialout 组）
- 检查串口设备是否正确连接

### 2. 自启动不生效

**Windows:**
- 检查注册表 `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`

**Linux:**
- systemd: `systemctl --user status serialinput.service`
- desktop: 检查 `~/.config/autostart/SerialInput.desktop`

**macOS:**
- 检查 `~/Library/LaunchAgents/com.serialinput.plist`
- 查看日志: `tail -f /tmp/serialinput.log`

### 3. 数据输入不正确

- 检查编码设置是否与设备匹配
- 检查波特率等串口参数
- 查看日志了解接收到的原始数据

## 构建说明

```bash
# 发布 Windows 版本
dotnet publish -c Release -r win-x64 --self-contained

# 发布 Linux 版本
dotnet publish -c Release -r linux-x64 --self-contained

# 发布 macOS 版本
dotnet publish -c Release -r osx-x64 --self-contained
```

## 许可证

[指定许可证类型]

## 贡献

欢迎提交问题和拉取请求。
