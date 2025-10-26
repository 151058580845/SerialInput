# 测试指南 / Testing Guide

本文档提供详细的测试步骤，用于验证 AutoConnect 功能和跨平台自启动功能。

## 测试环境准备

### 硬件要求
- 至少一个 USB 串口设备（扫码枪、电子秤、串口转接器等）
- 建议准备 2-3 个串口设备以测试多设备场景

### 软件要求
- Windows 10/11 或 Linux (Ubuntu 20.04+, Kylin V10, UOS V20+)
- .NET 9 Runtime
- 串口设备驱动程序

## 测试场景 1: AutoConnect 自动连接功能

### 1.1 单个串口自动连接测试

**步骤:**
1. 连接一个串口设备到电脑
2. 编辑 `appsettings.json`:
   ```json
   {
     "BarcodeService": {
       "AutoConnect": true
     }
   }
   ```
3. 启动程序: `./SerialInput` (Linux) 或 `SerialInput.exe` (Windows)
4. 观察日志输出

**预期结果:**
```
多串口服务启动
连接模式: 自动连接所有串口
检测到 1 个串口: COM3 (或 /dev/ttyUSB0)
成功连接到串口 COM3
已自动连接到串口: COM3
```

**验证:**
- [ ] 日志显示检测到串口
- [ ] 日志显示成功连接
- [ ] 使用扫码枪扫描条码
- [ ] 数据正确粘贴到文本编辑器

### 1.2 多个串口自动连接测试

**步骤:**
1. 连接 2-3 个串口设备
2. 保持 `AutoConnect: true`
3. 启动程序

**预期结果:**
```
检测到 3 个串口: COM3, COM4, COM5
成功连接到串口 COM3
成功连接到串口 COM4
成功连接到串口 COM5
```

**验证:**
- [ ] 所有串口都被检测并连接
- [ ] 每个设备的数据都能正确输出
- [ ] 不同设备数据不会混淆

### 1.3 配置连接模式测试

**步骤:**
1. 编辑 `appsettings.json`:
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
2. 启动程序

**预期结果:**
```
连接模式: 使用配置文件连接
已连接到 scanner (COM3)
```

**验证:**
- [ ] 只连接配置中指定的串口
- [ ] 其他串口被忽略
- [ ] 配置的串口正常工作

### 1.4 热插拔自动重连测试

**步骤:**
1. 启动程序（AutoConnect: true）
2. 拔掉串口设备
3. 等待 10 秒
4. 重新插入设备

**预期结果:**
- 拔掉后: 日志显示连接失败或端口不可用
- 插入后: 10 秒内自动重新连接
- 数据传输恢复正常

**验证:**
- [ ] 设备断开被检测到
- [ ] 设备重新连接成功
- [ ] 无需重启程序

## 测试场景 2: Windows 自启动功能

### 2.1 批处理脚本安装测试

**步骤:**
1. 双击运行 `install.bat`
2. 观察输出信息

**预期结果:**
```
正在设置扫码枪服务...
找到程序: C:\path\to\SerialInput.exe
停止现有服务实例...
设置开机自启...
Windows 用户登录自启设置成功！
程序将在用户登录时自动启动
安装成功！
```

**验证:**
- [ ] 安装成功消息显示
- [ ] 程序自动启动
- [ ] 任务栏/后台能看到进程

### 2.2 注册表验证

**步骤:**
1. 按 Win+R，输入 `regedit`
2. 导航到: `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`
3. 查找 `SerialInput` 项

**验证:**
- [ ] 注册表项存在
- [ ] 路径指向正确的 exe 文件
- [ ] 路径用引号包围

### 2.3 重启测试

**步骤:**
1. 重启电脑
2. 登录用户账户
3. 等待 10-30 秒
4. 打开任务管理器

**验证:**
- [ ] SerialInput.exe 进程自动运行
- [ ] 连接串口设备测试数据输出正常
- [ ] 日志文件有新内容

### 2.4 卸载测试

**步骤:**
1. 双击运行 `uninstall.bat`
2. 检查注册表
3. 重启测试

**验证:**
- [ ] 卸载成功消息显示
- [ ] 注册表项被删除
- [ ] 重启后程序不自动运行

## 测试场景 3: Linux (Ubuntu) 自启动功能

### 3.1 Shell 脚本安装测试

**步骤:**
```bash
# 1. 确保脚本可执行
chmod +x install.sh SerialInput

# 2. 运行安装脚本
./install.sh
```

**预期结果:**
```
======================================
Serial Input 用户登录自启动安装脚本
======================================
找到程序: /path/to/SerialInput
设置执行权限...
停止现有服务实例...
配置用户登录自启动...
Linux 用户登录自启设置成功！
桌面文件: /home/user/.config/autostart/SerialInput.desktop
程序将在用户登录桌面环境时自动启动
支持: Ubuntu, Kylin(麒麟), UOS(统信), Deepin 等系统
安装成功！
```

**验证:**
- [ ] 安装成功消息显示
- [ ] 程序自动启动
- [ ] 进程存在: `ps aux | grep SerialInput`

### 3.2 Desktop 文件验证

**步骤:**
```bash
# 检查文件存在
ls -la ~/.config/autostart/SerialInput.desktop

# 查看文件内容
cat ~/.config/autostart/SerialInput.desktop
```

**预期内容:**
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

**验证:**
- [ ] 文件存在且可执行
- [ ] Exec 路径正确
- [ ] 包含桌面环境兼容性标记

### 3.3 注销重新登录测试

**步骤:**
1. 注销当前用户会话
2. 重新登录
3. 等待桌面加载完成
4. 检查进程

```bash
# 检查进程
ps aux | grep SerialInput

# 或使用
pgrep -f SerialInput

# 查看状态
./status.sh
```

**验证:**
- [ ] 程序自动启动
- [ ] 串口自动连接
- [ ] 扫码数据正常输出

### 3.4 串口权限测试

**步骤:**
```bash
# 检查当前用户组
groups $USER

# 检查是否在 dialout 组
groups | grep dialout

# 如果不在，添加
sudo usermod -a -G dialout $USER

# 注销重新登录

# 检查串口权限
ls -l /dev/ttyUSB* /dev/ttyACM*
```

**验证:**
- [ ] 用户在 dialout 组中
- [ ] 可以访问串口设备
- [ ] 程序可以打开串口

### 3.5 卸载测试

**步骤:**
```bash
# 运行卸载脚本
./uninstall.sh

# 检查桌面文件
ls ~/.config/autostart/SerialInput.desktop

# 检查进程
ps aux | grep SerialInput

# 注销重新登录测试
```

**验证:**
- [ ] 卸载成功消息显示
- [ ] Desktop 文件被删除
- [ ] 进程被停止
- [ ] 重新登录后不自动启动

## 测试场景 4: Linux (Kylin/UOS) 特定测试

### 4.1 Kylin (麒麟) UKUI 桌面测试

**环境:** Kylin V10 with UKUI

**步骤:**
1. 同 Ubuntu 安装步骤
2. 注销重新登录
3. 观察 UKUI 启动器

**验证:**
- [ ] 自启动功能正常
- [ ] UKUI 兼容性良好
- [ ] 剪切板功能正常

### 4.2 UOS (统信) DDE 桌面测试

**环境:** UOS V20/V23 with DDE

**步骤:**
1. 同 Ubuntu 安装步骤
2. 检查 DDE 自启动管理器
   - 打开"控制中心" -> "通用" -> "启动程序"
3. 验证 Serial Input Service 在列表中

**验证:**
- [ ] 出现在启动程序列表
- [ ] 自启动功能正常
- [ ] DDE 兼容性良好

## 测试场景 5: 数据输出测试

### 5.1 剪切板输出测试 (Type 1)

**步骤:**
1. 打开记事本或任意文本编辑器
2. 点击输入框使其获得焦点
3. 使用扫码枪扫描条码

**预期结果:**
- 条码数据自动粘贴到输入框
- 日志显示: `[COM3] 收到数据: 123456789`
- 日志显示: `剪切板粘贴成功: 123456789`

**验证:**
- [ ] 数据自动粘贴
- [ ] 数据完整无误
- [ ] 中文字符正常显示（如果适用）

### 5.2 键盘模拟输入测试 (Type 2)

**配置:**
```json
{
  "Conn": [
    {
      "Type": 2,
      "PortName": "COM3",
      "Name": "scanner"
    }
  ]
}
```

**验证:**
- [ ] 字符逐个输入
- [ ] Unicode 字符正常
- [ ] 输入速度可控

### 5.3 中文数据测试

**步骤:**
1. 配置编码: `"Encoding": "utf-8"` 或 `"gb2312"`
2. 扫描包含中文的条码（如果设备支持）
3. 观察输出

**验证:**
- [ ] 中文正确显示
- [ ] 无乱码
- [ ] 编码自动识别

## 测试场景 6: 命令行功能测试

### 6.1 --install 命令测试

**Windows:**
```cmd
SerialInput.exe --install
```

**Linux:**
```bash
./SerialInput --install
```

**验证:**
- [ ] 显示成功消息
- [ ] 自启动配置生效
- [ ] 与脚本安装效果相同

### 6.2 --uninstall 命令测试

**验证:**
- [ ] 显示成功消息
- [ ] 自启动配置移除
- [ ] 与脚本卸载效果相同

### 6.3 --status 命令测试

**预期输出:**
```
开机自启: 已启用
运行状态: 正在运行
```

或 (Linux):
```
====================================
Serial Input 服务状态检查
====================================
开机自启: 已启用
运行状态: 正在运行
进程信息: ...
```

**验证:**
- [ ] 状态信息准确
- [ ] 进程信息显示
- [ ] 自启动状态正确

## 测试场景 7: 故障恢复测试

### 7.1 串口占用测试

**步骤:**
1. 用其他工具打开串口（如串口调试助手）
2. 启动 SerialInput

**预期结果:**
```
串口 COM3 打开失败，可能被占用或已断开
```

**验证:**
- [ ] 错误被正确捕获
- [ ] 程序不崩溃
- [ ] 继续尝试重连

### 7.2 设备意外断开测试

**步骤:**
1. 程序运行中
2. 拔掉 USB 串口设备
3. 观察日志

**预期结果:**
- 检测到断开
- 开始自动重连
- 10秒后尝试重连

**验证:**
- [ ] 断开被检测
- [ ] 自动重连机制启动
- [ ] 重新插入后恢复连接

### 7.3 配置文件错误测试

**步骤:**
1. 修改 `appsettings.json` 引入错误（如缺少引号）
2. 启动程序

**验证:**
- [ ] 显示配置错误
- [ ] 程序不崩溃
- [ ] 使用默认配置或拒绝启动

## 性能测试

### 8.1 多设备并发测试

**步骤:**
1. 连接 3-5 个串口设备
2. 同时从多个设备发送数据
3. 观察数据处理

**验证:**
- [ ] 所有数据被正确接收
- [ ] 数据不丢失
- [ ] 数据不混淆
- [ ] CPU 使用率合理

### 8.2 长时间运行测试

**步骤:**
1. 启动程序
2. 运行 24-48 小时
3. 定期扫码测试
4. 监控内存使用

**验证:**
- [ ] 无内存泄漏
- [ ] 性能稳定
- [ ] 日志文件大小合理
- [ ] 自动重连正常工作

## 测试检查清单

### 功能测试
- [ ] AutoConnect 自动连接所有串口
- [ ] 配置连接模式正常工作
- [ ] 剪切板输出正常
- [ ] 中文数据正常处理
- [ ] 多设备同时工作
- [ ] 自动重连机制

### Windows 自启动
- [ ] install.bat 安装成功
- [ ] 注册表项正确
- [ ] 重启后自动运行
- [ ] uninstall.bat 卸载成功
- [ ] --install 命令工作
- [ ] --status 命令工作

### Linux 自启动
- [ ] install.sh 安装成功
- [ ] Desktop 文件正确
- [ ] 注销重新登录后自动运行
- [ ] uninstall.sh 卸载成功
- [ ] 串口权限配置正确
- [ ] --install 命令工作

### 特定发行版
- [ ] Ubuntu 20.04+ 测试通过
- [ ] Kylin V10 测试通过
- [ ] UOS V20+ 测试通过
- [ ] Deepin 测试通过

### 故障处理
- [ ] 串口占用正确处理
- [ ] 设备断开恢复
- [ ] 配置错误处理
- [ ] 日志记录完整

## 测试报告模板

```
测试日期: YYYY-MM-DD
测试环境: 
  - 操作系统: 
  - 桌面环境: 
  - .NET 版本: 
  - 串口设备: 

测试结果:
  [ ] AutoConnect 功能: 通过/失败
  [ ] 自启动功能: 通过/失败
  [ ] 数据输出: 通过/失败
  [ ] 故障恢复: 通过/失败

发现的问题:
  1. 
  2. 

建议:
  1. 
  2. 

测试人员: 
```

## 调试技巧

### 查看日志
```bash
# Windows
type %APPDATA%\SerialInput\scanner_*.log

# Linux
tail -f ~/.local/share/SerialInput/scanner_*.log
```

### 检查进程
```bash
# Windows
tasklist | findstr SerialInput

# Linux
ps aux | grep SerialInput
pgrep -fl SerialInput
```

### 测试串口连接
```bash
# Linux - 列出串口
ls -l /dev/ttyUSB* /dev/ttyACM* /dev/ttyS*

# 测试串口通信
sudo apt install minicom
sudo minicom -D /dev/ttyUSB0
```

## 注意事项

1. **串口权限**: Linux 上确保用户在 dialout 组
2. **防火墙**: MQTT 测试时检查防火墙设置
3. **编码**: 测试不同编码的数据（UTF-8, GBK, GB2312）
4. **特殊字符**: 测试空格、换行、特殊字符
5. **长数据**: 测试超长条码数据
6. **高频数据**: 快速连续扫码测试

## 结论

完成以上所有测试场景后，可以确认：
- AutoConnect 功能完整可用
- 跨平台自启动功能稳定
- 支持 Windows、Ubuntu、Kylin、UOS 等系统
- 数据处理准确可靠
