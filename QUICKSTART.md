# SerialInput 快速入门指南

## 目录
- [安装](#安装)
- [基本使用](#基本使用)
- [配置说明](#配置说明)
- [常见场景](#常见场景)
- [自启动设置](#自启动设置)
- [故障排查](#故障排查)

## 安装

### Windows
1. 下载并解压程序包
2. 双击运行 `SerialInput.exe`

### Linux
1. 下载并解压程序包
2. 添加执行权限：
   ```bash
   chmod +x SerialInput
   chmod +x *.sh
   ```
3. 添加串口访问权限（首次使用）：
   ```bash
   sudo usermod -a -G dialout $USER
   ```
4. 重新登录以使权限生效

### macOS
1. 下载并解压程序包
2. 添加执行权限：
   ```bash
   chmod +x SerialInput
   chmod +x *.sh
   ```

## 基本使用

### 方式一：自动模式（最简单）

这是最简单的使用方式，适合大多数用户。

1. 编辑 `appsettings.json`，设置自动连接：
   ```json
   {
     "BarcodeService": {
       "AutoConnect": true
     },
     "Conn": []
   }
   ```

2. 运行程序：
   - Windows: 双击 `SerialInput.exe`
   - Linux/macOS: `./SerialInput`

3. 程序会自动：
   - 扫描所有可用串口
   - 连接所有串口设备
   - 将接收到的数据复制到剪贴板
   - 在支持的应用中自动粘贴

**就这么简单！** 插入扫码枪、RFID读卡器等串口设备，扫描/读取后数据会自动输入到当前焦点的输入框。

### 方式二：配置模式（高级）

如果你需要：
- 精确控制每个串口设备
- 使用不同的输入方式（键盘模拟、MQTT等）
- 自定义波特率等参数

请参考 [配置说明](#配置说明)。

## 配置说明

### 配置文件位置
`appsettings.json`

### 基本配置结构

```json
{
  "BarcodeService": {
    "AutoConnect": true,           // 是否自动连接所有串口
    "AutoInputEnabled": true,      // 是否启用自动输入
    "AddEnterAfterInput": false,   // 输入后添加回车键
    "AddTabAfterInput": false      // 输入后添加Tab键
  },
  "Conn": [
    // 串口设备配置列表
  ]
}
```

### AutoConnect 说明

| 值 | 行为 |
|---|------|
| `true` | 自动扫描并连接所有串口，使用默认设置 |
| `false` | 仅连接 `Conn` 中配置的串口 |
| 未设置且 `Conn` 为空 | 等同于 `true` |

### 串口配置 (Conn)

```json
{
  "Type": 1,                  // 输出类型：1=剪贴板，2=键盘，3=MQTT，4=HTTP
  "PortName": "COM3",        // 串口名称（Windows: COMx, Linux: /dev/ttyUSBx）
  "Name": "scanner",         // 设备标识名称
  "BaudRate": 9600,          // 波特率
  "DataBits": 8,             // 数据位
  "StopBits": 1,             // 停止位
  "Parity": "None",          // 校验位：None, Odd, Even
  "Encoding": "utf-8"        // 字符编码
}
```

### 输出类型 (Type)

| 类型 | 说明 | 适用场景 |
|-----|------|---------|
| 1 | 剪贴板粘贴 | 通用，适合大多数场景 |
| 2 | 键盘模拟 | 需要逐字输入的场景 |
| 3 | MQTT发送 | 物联网集成 |
| 4 | HTTP发送 | Web服务集成 |

## 常见场景

### 场景1: 单个扫码枪（最常见）

**配置文件 (appsettings.json):**
```json
{
  "BarcodeService": {
    "AutoConnect": true,
    "AddEnterAfterInput": true
  },
  "Conn": []
}
```

**说明:**
- 自动连接扫码枪
- 扫描后自动输入条码
- 输入后自动按回车键
- 无需知道具体串口号

### 场景2: 多个设备，不同用途

**配置文件:**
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
      "Name": "RFID",
      "BaudRate": 115200
    }
  ]
}
```

**说明:**
- COM3 扫码枪使用剪贴板模式
- COM5 RFID使用键盘模拟模式
- 精确控制每个设备

### 场景3: 仓库管理，数据上传MQTT

**配置文件:**
```json
{
  "BarcodeService": {
    "AutoConnect": false
  },
  "Conn": [
    {
      "Type": 3,
      "PortName": "COM7",
      "Name": "电子秤",
      "BaudRate": 9600,
      "Conn": "192.168.1.100:1883:admin:password",
      "Topic": "warehouse/scale/data"
    }
  ]
}
```

## 自启动设置

### Windows

#### 安装
```cmd
SerialInput.exe --install
```
或双击运行 `install.bat`

#### 卸载
```cmd
SerialInput.exe --uninstall
```
或双击运行 `uninstall.bat`

#### 查看状态
```cmd
SerialInput.exe --status
```
或双击运行 `status.bat`

### Linux

#### 安装
```bash
./install.sh
```

选择安装方式：
1. **systemd 用户服务** (推荐)
   - 支持日志查看
   - 自动重启
   - 可以在用户未登录时运行
   
2. **.desktop 自启动** (兼容模式)
   - 适合不支持 systemd 的系统
   - 仅在用户登录后启动

#### 卸载
```bash
./uninstall.sh
```

#### 查看状态
```bash
./status.sh
```

#### 查看日志 (systemd方式)
```bash
# 实时日志
journalctl --user -u serialinput.service -f

# 最近50条日志
journalctl --user -u serialinput.service -n 50
```

#### 管理服务 (systemd方式)
```bash
# 启动服务
systemctl --user start serialinput.service

# 停止服务
systemctl --user stop serialinput.service

# 重启服务
systemctl --user restart serialinput.service

# 查看状态
systemctl --user status serialinput.service
```

### macOS

#### 安装
```bash
./install-macos.sh
```

#### 卸载
```bash
./uninstall-macos.sh
```

#### 查看日志
```bash
tail -f /tmp/serialinput.log
```

## 故障排查

### 1. 程序无法启动

**症状:** 双击程序无反应或立即退出

**解决方案:**
1. 检查是否安装了 .NET 9.0 Runtime
2. Windows: 查看日志文件 `%APPDATA%\SerialInput\scanner_*.log`
3. Linux: 查看日志文件 `~/.local/share/SerialInput/scanner_*.log`
4. 确保配置文件 `appsettings.json` 格式正确

### 2. 串口无法连接

**症状:** 日志显示"串口不存在"或"打开失败"

**解决方案:**

**Windows:**
1. 打开设备管理器，确认串口设备存在
2. 检查串口号（如 COM3）是否正确
3. 确保没有其他程序占用串口

**Linux:**
1. 检查串口设备是否存在：
   ```bash
   ls /dev/ttyUSB* /dev/ttyACM*
   ```
2. 确认有串口访问权限：
   ```bash
   groups | grep dialout
   ```
   如果没有 dialout 组，执行：
   ```bash
   sudo usermod -a -G dialout $USER
   ```
   然后重新登录

**macOS:**
1. 检查串口设备：
   ```bash
   ls /dev/tty.*
   ```

### 3. 数据无法输入

**症状:** 串口已连接，接收到数据，但无法输入到应用中

**解决方案:**
1. 确保目标应用的输入框处于焦点状态
2. 检查目标应用是否在阻止列表中（`BlockedApplications`）
3. 尝试切换输入类型：
   - Type 1 (剪贴板) → Type 2 (键盘模拟)
4. Linux: 确保安装了 xdotool：
   ```bash
   sudo apt install xdotool
   ```

### 4. 自启动不生效

**症状:** 设置自启动后，重启电脑程序没有运行

**解决方案:**

**Windows:**
```cmd
SerialInput.exe --status
```
检查注册表项是否存在

**Linux (systemd方式):**
```bash
systemctl --user status serialinput.service
```
检查服务状态和错误信息

**Linux (desktop方式):**
检查文件是否存在：
```bash
ls -la ~/.config/autostart/SerialInput.desktop
```

**macOS:**
```bash
launchctl list | grep serialinput
```
检查服务是否加载

### 5. 数据乱码

**症状:** 接收到的数据显示为乱码

**解决方案:**
1. 检查串口设备的实际编码格式
2. 修改配置文件中的 `Encoding` 参数：
   - `utf-8` - UTF-8编码（默认）
   - `gbk` - 简体中文GBK编码
   - `gb2312` - 简体中文GB2312编码
   - `big5` - 繁体中文Big5编码
3. 检查波特率等参数是否与设备匹配

### 6. 自动连接找不到设备

**症状:** AutoConnect 为 true，但没有连接任何串口

**解决方案:**
1. 确认串口设备已正确连接
2. 手动检查可用串口：
   ```cmd
   # Windows (PowerShell)
   [System.IO.Ports.SerialPort]::GetPortNames()
   
   # Linux
   ls /dev/ttyUSB* /dev/ttyACM*
   ```
3. 尝试使用配置模式，手动指定串口

## 获取帮助

### 查看程序状态
```bash
./SerialInput --status
```

### 查看日志

**Windows:**
```
%APPDATA%\SerialInput\scanner_YYYYMMDD.log
```

**Linux:**
```bash
# 文件日志
~/.local/share/SerialInput/scanner_YYYYMMDD.log

# systemd 日志
journalctl --user -u serialinput.service -f
```

**macOS:**
```
~/Library/Application Support/SerialInput/scanner_YYYYMMDD.log
/tmp/serialinput.log
```

## 高级提示

### 1. 性能优化
- 对于高频率数据输入，使用键盘模拟 (Type 2) 可能比剪贴板模式更稳定
- 调整 `InputDelay` 参数以匹配目标应用的响应速度

### 2. 安全性
- 使用 `AllowedApplications` 白名单限制可以接收输入的应用
- 使用 `BlockedApplications` 黑名单阻止危险应用（如终端、命令提示符）

### 3. 多用户环境
- Linux systemd 方式支持 loginctl linger，可以在用户未登录时运行
- Windows 注册表方式仅在当前用户登录时运行

### 4. 生产环境
- 建议关闭控制台窗口（Windows 会自动隐藏）
- 定期检查日志文件大小
- 使用 MQTT 或 HTTP 模式集成到现有系统

## 示例配置文件

更多配置示例请参考 `appsettings.example.json` 文件。
