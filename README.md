# Serial Input Service

串口输入服务 - 支持扫码枪、电子秤等串口设备的数据采集和处理

## 主要特性

- ✅ 多串口同时管理
- ✅ 自动连接和断线重连
- ✅ 支持两种连接模式:
  - **自动连接模式**: 自动发现并连接所有可用串口
  - **配置连接模式**: 根据配置文件连接指定串口
- ✅ 多种数据输出方式:
  - 剪切板粘贴
  - 模拟键盘输入
  - MQTT 发布
- ✅ 跨平台支持 (Windows / Linux)
- ✅ 用户登录自启动
  - Windows: 注册表启动项
  - Linux: XDG autostart (支持 Ubuntu, Kylin, UOS 等)

## 快速开始

### 1. 配置文件

编辑 `appsettings.json`:

```json
{
  "BarcodeService": {
    "AutoConnect": true,  // true=自动连接所有串口, false=使用配置连接
    "AutoInputEnabled": true,
    "AddEnterAfterInput": false,
    "AddTabAfterInput": false
  },
  "Conn": [
    {
      "Type": 1,           // 1=剪切板, 2=键盘输入, 3=MQTT
      "PortName": "COM9",  // 串口名称 (可为空，自动查找)
      "Name": "scanner",   // 设备名称
      "BaudRate": 9600,
      "DataBits": 8,
      "StopBits": 1,
      "Parity": "None"
    }
  ]
}
```

### 2. 运行程序

#### Windows

```cmd
SerialInput.exe
```

#### Linux

```bash
./SerialInput
```

### 3. 安装自启动

详细说明请参考 [AUTOSTART_README.md](AUTOSTART_README.md)

#### Windows

```cmd
install.bat
```

或

```cmd
SerialInput.exe --install
```

#### Linux

```bash
./install.sh
```

或

```bash
./SerialInput --install
```

## AutoConnect 配置说明

### AutoConnect = true (自动连接模式)

- 程序启动时自动扫描并连接所有可用串口
- 使用默认配置 (9600, 8N1)
- 所有数据通过剪切板输出
- 适合简单场景，无需复杂配置

```json
{
  "BarcodeService": {
    "AutoConnect": true
  }
}
```

### AutoConnect = false (配置连接模式)

- 只连接 `Conn` 数组中配置的串口
- 可以为每个串口指定不同的参数和输出方式
- 适合需要精确控制的场景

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
    },
    {
      "Type": 2,
      "PortName": "COM4",
      "Name": "scale",
      "BaudRate": 4800
    }
  ]
}
```

## 数据输出类型

### Type 1: 剪切板输出

数据写入剪切板，然后模拟 Ctrl+V 粘贴到当前焦点窗口

### Type 2: 键盘输入

逐字符模拟键盘输入，支持 Unicode 字符

### Type 3: MQTT 发送

通过 MQTT 协议发送到指定主题

```json
{
  "Type": 3,
  "PortName": "COM5",
  "Name": "scale",
  "Conn": "localhost:1883:username:password",
  "Topic": "device/scale/data"
}
```

## 命令行参数

```bash
# 安装自启动
SerialInput --install

# 卸载自启动
SerialInput --uninstall

# 查看状态
SerialInput --status
```

## Linux 串口权限

在 Linux 上使用串口需要适当的权限:

```bash
# 将当前用户添加到 dialout 组
sudo usermod -a -G dialout $USER

# 注销并重新登录以使更改生效
```

## 支持的 Linux 发行版

- Ubuntu (所有版本)
- Kylin OS (麒麟操作系统)
- UOS (统信操作系统)
- Deepin
- 其他支持 XDG autostart 的发行版

## 日志位置

### Windows

```
%APPDATA%\SerialInput\scanner_YYYYMMDD.log
```

### Linux

```
~/.local/share/SerialInput/scanner_YYYYMMDD.log
```

## 故障排除

### 串口连接失败

1. 检查串口设备是否存在
   - Windows: 设备管理器
   - Linux: `ls /dev/ttyUSB* /dev/ttyACM*`

2. 检查串口权限 (Linux)
   ```bash
   groups $USER  # 确认用户在 dialout 组中
   ```

3. 检查其他程序是否占用串口

### 自启动不生效

1. Windows: 检查注册表
   ```
   HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Run
   ```

2. Linux: 检查 desktop 文件
   ```bash
   ls -la ~/.config/autostart/SerialInput.desktop
   ```

### 查看日志

```bash
# Windows
type %APPDATA%\SerialInput\scanner_*.log

# Linux
cat ~/.local/share/SerialInput/scanner_*.log
```

## 构建说明

### 发布 Windows 版本

```bash
dotnet publish -c Release -r win-x64 --self-contained
```

### 发布 Linux 版本

```bash
dotnet publish -c Release -r linux-x64 --self-contained
```

## 系统要求

- .NET 9.0 Runtime
- Windows 7+ / Linux (glibc 2.27+)
- 串口设备支持

## 许可证

(请添加您的许可证信息)

## 贡献

欢迎提交问题和拉取请求！

## 更新日志

### v2.0.0

- ✨ 新增 AutoConnect 功能，支持自动连接所有串口
- ✨ 改进 Linux 自启动支持 (Ubuntu, Kylin, UOS)
- ✨ 新增 Linux 安装脚本 (install.sh, uninstall.sh, status.sh)
- 📝 完善文档和使用说明
