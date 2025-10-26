#!/bin/bash

# SerialInput 安装脚本 - macOS
# 此脚本会将应用设置为开机自启

set -e

APP_NAME="SerialInput"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXE_PATH="$SCRIPT_DIR/SerialInput"

echo "======================================"
echo "  $APP_NAME 安装程序 (macOS)"
echo "======================================"
echo ""

# 检查可执行文件是否存在
if [ ! -f "$EXE_PATH" ]; then
    echo "错误: 找不到 $EXE_PATH"
    exit 1
fi

# 确保可执行权限
chmod +x "$EXE_PATH"

echo "可执行文件路径: $EXE_PATH"
echo ""

# 创建 LaunchAgents 目录
LAUNCH_AGENTS_DIR="$HOME/Library/LaunchAgents"
mkdir -p "$LAUNCH_AGENTS_DIR"

# 创建 plist 文件
PLIST_FILE="$LAUNCH_AGENTS_DIR/com.serialinput.plist"

cat > "$PLIST_FILE" << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>Label</key>
    <string>com.serialinput</string>
    <key>ProgramArguments</key>
    <array>
        <string>$EXE_PATH</string>
    </array>
    <key>RunAtLoad</key>
    <true/>
    <key>KeepAlive</key>
    <true/>
    <key>StandardOutPath</key>
    <string>/tmp/serialinput.log</string>
    <key>StandardErrorPath</key>
    <string>/tmp/serialinput.err</string>
</dict>
</plist>
EOF

echo "LaunchAgent 配置文件已创建: $PLIST_FILE"

# 加载 LaunchAgent
launchctl unload "$PLIST_FILE" 2>/dev/null || true
launchctl load "$PLIST_FILE"

echo ""
echo "✓ macOS LaunchAgent 安装成功！"
echo ""
echo "======================================"
echo "  安装完成！"
echo "======================================"
echo ""
echo "管理命令:"
echo "  查看状态: launchctl list | grep serialinput"
echo "  停止服务: launchctl unload '$PLIST_FILE'"
echo "  启动服务: launchctl load '$PLIST_FILE'"
echo "  查看日志: tail -f /tmp/serialinput.log"
echo ""
echo "提示:"
echo "- 应用将在系统启动时自动运行"
echo "- 运行 '$EXE_PATH --status' 查看详细状态"
echo "- 运行 '$SCRIPT_DIR/uninstall-macos.sh' 卸载"
echo ""
