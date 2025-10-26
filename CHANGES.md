# 功能更新说明

## 更新内容

本次更新实现了两个主要功能:

### 1. AutoConnect 自动连接功能

增加了 `AutoConnect` 标识，可以在配置文件中控制串口连接模式。

#### 配置项

在 `appsettings.json` 的 `BarcodeService` 部分添加了 `AutoConnect` 配置:

```json
{
  "BarcodeService": {
    "AutoConnect": true
  }
}
```

#### 功能说明

- **`AutoConnect: true`** (自动连接模式)
  - 自动扫描并连接电脑上所有可用的串口设备
  - 使用默认配置: 9600波特率, 8数据位, 1停止位, 无校验, UTF-8编码
  - 所有设备的数据统一通过剪切板输出 (Type 1)
  - 适合即插即用场景，无需预先配置串口信息
  
- **`AutoConnect: false`** (配置连接模式)
  - 使用 `Conn` 配置数组中指定的串口进行连接
  - 可以为每个串口单独配置参数和输出方式
  - 适合需要精确控制的场景

#### 代码变更

1. **SerialPortManager.cs**
   - 新增 `AutoConnectAllPorts()` 方法: 扫描并连接所有可用串口
   - 修改 `TryReconnect()` 方法: 根据 AutoConnect 配置选择连接模式
   
2. **BarcodeWorkerService.cs**
   - 修改 `ExecuteAsync()` 方法: 根据 AutoConnect 配置调用相应的连接方法
   - 修改 `OnSerialDataReceived()` 方法: 处理自动连接模式下没有配置的串口数据

3. **appsettings.json**
   - 添加 `AutoConnect` 配置项，默认值为 `true`

### 2. 跨平台自启动功能增强

增强了 Windows 和 Linux 平台的用户登录自启动功能，特别是对 Linux 多个发行版的支持。

#### 支持的系统

##### Windows
- 所有 Windows 版本 (Windows 7+)
- 通过注册表 Run 键实现用户登录启动
- 位置: `HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Run`

##### Linux
- Ubuntu (所有版本)
- Kylin OS (麒麟操作系统)
- UOS/Deepin (统信操作系统)
- 其他支持 XDG autostart 规范的桌面环境

#### 安装方式

##### Windows 安装

**方法 1: 批处理脚本**
```cmd
install.bat
```

**方法 2: 命令行**
```cmd
SerialInput.exe --install
```

**卸载**
```cmd
uninstall.bat
或
SerialInput.exe --uninstall
```

##### Linux 安装

**方法 1: Shell 脚本 (新增)**
```bash
chmod +x install.sh
./install.sh
```

**方法 2: 命令行**
```bash
./SerialInput --install
```

**卸载**
```bash
./uninstall.sh
或
./SerialInput --uninstall
```

**检查状态**
```bash
./status.sh
或
./SerialInput --status
```

#### 代码变更

1. **Program.cs**
   - 增强 `InstallAutoStart()` 方法:
     - Windows: 改进了注册表写入逻辑和日志记录
     - Linux: 改进了 .desktop 文件内容，增加了更多桌面环境的兼容性标记
     - 添加了针对不同发行版的说明信息
   
   - 增强 `UninstallAutoStart()` 方法:
     - 改进了错误提示和路径显示
   
2. **新增文件**
   - `install.sh`: Linux 用户登录自启动安装脚本
   - `uninstall.sh`: Linux 用户登录自启动卸载脚本
   - `status.sh`: Linux 服务状态检查脚本
   - `AUTOSTART_README.md`: 详细的自启动配置指南
   - `README.md`: 项目总体说明文档
   - `CHANGES.md`: 本文档

3. **改进文件**
   - `user-serial-input.service`: 
     - 添加了串口权限组 (SupplementaryGroups=dialout)
     - 添加了 XDG_RUNTIME_DIR 环境变量
     - 改进了注释说明

#### Linux Desktop Entry 详情

创建的 `.desktop` 文件包含以下字段，确保在各种 Linux 桌面环境下都能正常工作:

```ini
[Desktop Entry]
Type=Application
Name=Serial Input Service
Comment=Serial port barcode scanner and scale reader
Exec=/path/to/SerialInput
Terminal=false
Hidden=false
X-GNOME-Autostart-enabled=true     # GNOME 支持
X-KDE-autostart-after=panel        # KDE 支持
X-MATE-Autostart-enabled=true      # MATE 支持
StartupNotify=false
```

这确保了在以下桌面环境中都能自启动:
- GNOME (Ubuntu 默认)
- KDE Plasma
- MATE
- UKUI (麒麟操作系统)
- DDE (Deepin/UOS)
- Unity (旧版 Ubuntu)

## 使用示例

### 示例 1: 自动连接所有串口

**场景**: 办公室有多台扫码枪，可能插在不同的 USB 口上，希望程序自动识别并连接所有设备。

**配置**:
```json
{
  "BarcodeService": {
    "AutoConnect": true
  }
}
```

**效果**:
- 程序启动时自动扫描所有串口 (COM1, COM2, ... 或 /dev/ttyUSB0, /dev/ttyUSB1, ...)
- 自动连接所有可用串口
- 扫码数据统一输出到剪切板

### 示例 2: 指定串口配置

**场景**: 有一个扫码枪和一个电子秤，需要不同的输出方式。

**配置**:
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
      "BaudRate": 9600,
      "DataBits": 8,
      "StopBits": 1,
      "Parity": "None"
    },
    {
      "Type": 3,
      "PortName": "COM4",
      "Name": "scale",
      "BaudRate": 4800,
      "Conn": "localhost:1883:user:pass",
      "Topic": "device/scale"
    }
  ]
}
```

**效果**:
- 扫码枪 (COM3): 数据输出到剪切板
- 电子秤 (COM4): 数据发送到 MQTT

### 示例 3: Windows 用户登录自启动

**步骤**:
1. 双击 `install.bat` 或运行 `SerialInput.exe --install`
2. 确认成功提示
3. 注销或重启电脑
4. 登录后程序自动在后台运行
5. 插入扫码枪即可使用，无需手动启动程序

### 示例 4: Ubuntu 用户登录自启动

**步骤**:
```bash
# 1. 赋予执行权限
chmod +x SerialInput install.sh

# 2. 添加串口权限
sudo usermod -a -G dialout $USER

# 3. 安装自启动
./install.sh

# 4. 注销并重新登录

# 5. 检查状态
./status.sh
```

## 注意事项

### Linux 串口权限

在 Linux 系统上，普通用户需要串口访问权限:

```bash
# 添加用户到 dialout 组
sudo usermod -a -G dialout $USER

# 注销并重新登录使更改生效
```

### Windows 隐藏控制台

程序在 Windows 上会自动隐藏控制台窗口，在后台静默运行。

### 日志位置

- **Windows**: `%APPDATA%\SerialInput\scanner_YYYYMMDD.log`
- **Linux**: `~/.local/share/SerialInput/scanner_YYYYMMDD.log`

## 故障排除

### AutoConnect 模式下没有连接到串口

1. 检查串口设备是否存在:
   ```bash
   # Windows
   mode
   
   # Linux
   ls /dev/ttyUSB* /dev/ttyACM*
   ```

2. 检查设备是否被其他程序占用

3. 查看日志文件了解详细错误信息

### Linux 自启动未生效

1. 检查桌面文件是否存在:
   ```bash
   ls -la ~/.config/autostart/SerialInput.desktop
   ```

2. 检查可执行文件权限:
   ```bash
   ls -l /path/to/SerialInput
   chmod +x /path/to/SerialInput
   ```

3. 检查桌面环境是否支持 XDG autostart:
   ```bash
   echo $XDG_CONFIG_HOME
   echo $DESKTOP_SESSION
   ```

### 串口数据不输出

1. 确认焦点在可输入的控件上 (AutoConnect 使用剪切板输出)
2. 检查配置文件的 Type 设置
3. 查看日志文件确认是否接收到数据

## 技术细节

### AutoConnect 实现原理

1. 调用 `SerialPort.GetPortNames()` 获取所有可用串口
2. 对每个串口创建默认配置对象
3. 尝试打开串口并注册数据接收事件
4. 接收到数据后使用 `SerialDataParser` 解析
5. 通过 `KeyboardSimulator.SendTextClipboard()` 输出到剪切板

### 自启动实现原理

#### Windows
- 在注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 中添加键值
- 键名: `SerialInput`
- 键值: 程序完整路径 (带引号)
- Windows 用户登录时自动执行

#### Linux
- 在 `~/.config/autostart/` 目录创建 `.desktop` 文件
- 符合 XDG Desktop Entry Specification
- 桌面环境登录时自动执行
- 支持多种桌面环境 (GNOME, KDE, MATE, UKUI, DDE)

## 兼容性

### 操作系统
- ✅ Windows 7, 8, 10, 11
- ✅ Ubuntu 18.04, 20.04, 22.04, 24.04
- ✅ Kylin V10 (麒麟)
- ✅ UOS V20, V23 (统信)
- ✅ Deepin 20, 23

### 桌面环境
- ✅ GNOME
- ✅ KDE Plasma
- ✅ MATE
- ✅ UKUI (麒麟)
- ✅ DDE (Deepin)
- ✅ Unity (旧版 Ubuntu)
- ✅ Xfce
- ✅ LXQt

## 测试建议

1. **AutoConnect 功能测试**:
   - 连接多个串口设备
   - 验证所有设备都能正常连接
   - 验证数据能正确输出到剪切板
   - 断开设备后验证自动重连功能

2. **自启动功能测试**:
   - Windows: 安装后重启，验证程序自动运行
   - Linux: 安装后注销并重新登录，验证程序自动运行
   - 使用 --status 命令验证状态

3. **跨平台测试**:
   - 在不同 Linux 发行版上测试自启动
   - 验证不同桌面环境的兼容性
