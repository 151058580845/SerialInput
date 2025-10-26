# Serial Input 自启动配置指南

## 功能说明

Serial Input 支持在 Windows 和 Linux 系统上设置为用户登录时自动启动。

## AutoConnect 配置

在 `appsettings.json` 中的 `BarcodeService` 部分有一个 `AutoConnect` 设置:

```json
{
  "BarcodeService": {
    "AutoConnect": true
  }
}
```

- **`AutoConnect: true`** - 自动连接电脑上所有可用的串口，使用默认配置（9600波特率，8数据位，1停止位，无校验），数据通过剪切板输出
- **`AutoConnect: false`** - 使用 `Conn` 配置节中指定的串口配置进行连接

## Windows 自启动

### 安装方法

#### 方法 1: 使用批处理脚本（推荐）

1. 双击运行 `install.bat`
2. 程序会自动设置为用户登录时启动
3. 服务会立即在后台运行

#### 方法 2: 使用命令行

```cmd
SerialInput.exe --install
```

### 卸载方法

#### 方法 1: 使用批处理脚本

1. 双击运行 `uninstall.bat`

#### 方法 2: 使用命令行

```cmd
SerialInput.exe --uninstall
```

### 检查状态

```cmd
SerialInput.exe --status
```

或运行 `status.bat`

### 注册表位置

```
HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Run
```

## Linux 自启动

支持的 Linux 发行版:
- Ubuntu (所有版本)
- Kylin OS (麒麟操作系统)
- UOS (统信操作系统)
- Deepin
- 其他支持 XDG autostart 规范的桌面环境

### 安装方法

#### 方法 1: 使用 Shell 脚本（推荐）

```bash
chmod +x install.sh
./install.sh
```

#### 方法 2: 使用命令行

```bash
./SerialInput --install
```

### 卸载方法

#### 方法 1: 使用 Shell 脚本

```bash
./uninstall.sh
```

#### 方法 2: 使用命令行

```bash
./SerialInput --uninstall
```

### 检查状态

```bash
./status.sh
```

或

```bash
./SerialInput --status
```

### 配置文件位置

```
~/.config/autostart/SerialInput.desktop
```

### Desktop Entry 内容示例

```ini
[Desktop Entry]
Type=Application
Name=Serial Input Service
Comment=Serial port barcode scanner and scale reader
Exec=/path/to/SerialInput
Terminal=false
Hidden=false
X-GNOME-Autostart-enabled=true
X-KDE-autostart-after=panel
X-MATE-Autostart-enabled=true
StartupNotify=false
```

## 特定发行版注意事项

### Ubuntu

- 支持 GNOME、Unity、KDE 等桌面环境
- 自动启动配置存放在 `~/.config/autostart/`

### Kylin OS (麒麟操作系统)

- 基于 Ubuntu，完全兼容
- 支持 UKUI 桌面环境
- 使用标准 XDG autostart 机制

### UOS/Deepin (统信操作系统)

- 基于 Debian
- 支持 DDE (Deepin Desktop Environment)
- 使用标准 XDG autostart 机制

## 串口权限配置 (Linux)

在 Linux 上，用户需要串口访问权限:

```bash
# 添加当前用户到 dialout 组
sudo usermod -a -G dialout $USER

# 注销并重新登录以使更改生效
```

或者针对特定串口设置权限:

```bash
sudo chmod 666 /dev/ttyUSB0
```

## 日志位置

### Windows

```
%APPDATA%\SerialInput\scanner_YYYYMMDD.log
```

通常在: `C:\Users\用户名\AppData\Roaming\SerialInput\`

### Linux

```
~/.local/share/SerialInput/scanner_YYYYMMDD.log
```

或通过 journalctl 查看:

```bash
journalctl --user -u serial-input -f
```

## 故障排除

### Windows

1. **自启动未生效**
   - 检查注册表中是否有对应项
   - 确保程序路径正确
   - 查看日志文件

2. **程序无法启动**
   - 检查是否有权限问题
   - 查看事件查看器中的错误信息

### Linux

1. **自启动未生效**
   - 检查 `~/.config/autostart/SerialInput.desktop` 是否存在
   - 确保文件有执行权限: `chmod +x ~/.config/autostart/SerialInput.desktop`
   - 检查桌面环境是否支持 XDG autostart

2. **串口权限问题**
   - 确保用户在 `dialout` 组中: `groups $USER`
   - 检查串口设备权限: `ls -l /dev/ttyUSB*`

3. **检查进程是否运行**
   ```bash
   ps aux | grep SerialInput
   pgrep -f SerialInput
   ```

4. **查看实时日志**
   ```bash
   tail -f ~/.local/share/SerialInput/scanner_*.log
   ```

## 高级配置

### 系统服务 (Linux)

如果需要作为系统服务运行（而不是用户登录时启动），可以使用 systemd 服务文件:

```bash
# 复制服务文件
sudo cp user-serial-input.service /etc/systemd/system/

# 编辑服务文件，修改用户和路径
sudo nano /etc/systemd/system/user-serial-input.service

# 启用并启动服务
sudo systemctl enable user-serial-input.service
sudo systemctl start user-serial-input.service

# 查看状态
sudo systemctl status user-serial-input.service
```

## 使用示例

### 场景 1: 自动连接所有串口

```json
{
  "BarcodeService": {
    "AutoConnect": true
  }
}
```

程序会自动发现并连接所有可用串口，数据输出到剪切板。

### 场景 2: 指定串口配置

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

程序只连接配置文件中指定的串口。
