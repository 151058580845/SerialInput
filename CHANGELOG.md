# Changelog

## [Unreleased]

### Added

#### 自动连接功能 (AutoConnect)
- 新增 `AutoConnect` 配置项，位于 `appsettings.json` 的 `BarcodeService` 部分
- 当 `AutoConnect: true` 时，程序会自动扫描并连接所有可用串口
- 当 `AutoConnect: false` 时，使用配置文件中的串口列表
- 当串口配置为空时，自动回退到扫描所有串口
- 自动连接的串口默认使用剪贴板输入模式（Type: 1）
- 自动连接使用默认参数：波特率 9600，8数据位，1停止位，无校验

#### 跨平台自启动功能
- **Windows**: 支持通过注册表设置开机自启动
- **Linux**: 支持两种自启动方式
  - systemd 用户服务（推荐，支持日志管理和自动重启）
  - .desktop 文件（兼容模式）
  - 自动启用 loginctl linger，允许用户服务在没有登录会话时运行
- **macOS**: 支持通过 LaunchAgents 设置开机自启动

#### 安装脚本
- `install.sh` - Linux 安装脚本，支持选择安装方式
- `uninstall.sh` - Linux 卸载脚本
- `status.sh` - Linux 状态检查脚本，显示详细的运行状态
- `install-macos.sh` - macOS 安装脚本
- `uninstall-macos.sh` - macOS 卸载脚本
- `install.bat` - Windows 安装脚本（已存在）
- `uninstall.bat` - Windows 卸载脚本（已存在）
- `status.bat` - Windows 状态检查脚本（已存在）

#### 命令行参数
- `--install` / `/install` - 安装开机自启动
- `--uninstall` / `/uninstall` - 卸载开机自启动
- `--status` / `/status` - 查看运行状态和配置信息

#### 文档
- `README.md` - 完整的使用文档，包含配置说明、使用场景和故障排查

### Changed

#### SerialPortManager
- 重构 `AutoConnect()` 方法，支持自动扫描和配置两种模式
- 新增 `AutoConnectAllPorts()` 私有方法，用于扫描和连接所有可用串口
- 改进日志输出，更清晰地显示连接状态

#### BarcodeWorkerService
- 改进数据接收处理，当串口没有配置时使用默认剪贴板模式
- 防止未配置的串口数据丢失

#### Program.cs
- 增强跨平台自启动支持
  - Windows: 优化注册表操作
  - Linux: 新增 systemd 用户服务支持
  - macOS: 新增 LaunchAgents 支持
- 改进状态检查功能
  - 显示自启动方式
  - 显示可用串口列表
  - 优化进程检测逻辑
- 改进卸载功能，支持多种自启动方式的清理

### Fixed
- 修复自动连接模式下串口数据处理问题
- 修复 Linux 下自启动在不同桌面环境的兼容性问题

## 使用说明

### 快速开始

#### 1. 自动连接模式（推荐）
修改 `appsettings.json`：
```json
{
  "BarcodeService": {
    "AutoConnect": true
  },
  "Conn": []
}
```

运行程序后，会自动连接所有可用串口，并将数据复制到剪贴板。

#### 2. 配置模式
```json
{
  "BarcodeService": {
    "AutoConnect": false
  },
  "Conn": [
    {
      "Type": 1,
      "PortName": "COM3",
      "Name": "scanner",
      "BaudRate": 9600
    }
  ]
}
```

### 安装自启动

#### Windows
```cmd
SerialInput.exe --install
```

#### Linux
```bash
chmod +x install.sh
./install.sh
```

#### macOS
```bash
chmod +x install-macos.sh
./install-macos.sh
```

### 查看状态

所有平台都支持：
```bash
SerialInput --status
```

Linux 还可以使用：
```bash
./status.sh
```

### 卸载

#### Windows
```cmd
SerialInput.exe --uninstall
```

#### Linux
```bash
./uninstall.sh
```

#### macOS
```bash
./uninstall-macos.sh
```

## 技术细节

### 自动连接实现
- 使用 `SerialPort.GetPortNames()` 获取所有可用串口
- 为每个串口创建默认配置
- 尝试连接，失败的串口会在定时器中重试

### Linux systemd 用户服务
- 服务文件位置: `~/.config/systemd/user/serialinput.service`
- 支持日志查看: `journalctl --user -u serialinput.service`
- 支持服务管理: `systemctl --user [start|stop|status] serialinput.service`
- 启用 linger 后，服务可在用户未登录时运行

### macOS LaunchAgents
- plist 文件位置: `~/Library/LaunchAgents/com.serialinput.plist`
- 日志文件: `/tmp/serialinput.log`
- 错误日志: `/tmp/serialinput.err`

## 兼容性

- Windows 10 及以上
- Linux (任何支持 systemd 或 XDG autostart 的发行版)
- macOS 10.15 及以上
- .NET 9.0 Runtime

## 已知问题

- Linux 下需要 dialout 组权限才能访问串口
- macOS 下需要授予终端或应用辅助功能权限才能使用键盘模拟

## 贡献者

[添加贡献者信息]
