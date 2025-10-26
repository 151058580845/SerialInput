#!/bin/bash

# SerialInput 卸载脚本 - macOS

set -e

APP_NAME="SerialInput"

echo "======================================"
echo "  $APP_NAME 卸载程序 (macOS)"
echo "======================================"
echo ""

PLIST_FILE="$HOME/Library/LaunchAgents/com.serialinput.plist"

if [ -f "$PLIST_FILE" ]; then
    echo "正在卸载 LaunchAgent..."
    launchctl unload "$PLIST_FILE" 2>/dev/null || true
    rm -f "$PLIST_FILE"
    echo "✓ LaunchAgent 已卸载"
    echo ""
    echo "======================================"
    echo "  卸载完成！"
    echo "======================================"
else
    echo "未找到已安装的 LaunchAgent"
fi

echo ""
