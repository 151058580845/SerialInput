#!/bin/bash

# SerialInput 卸载脚本 - Linux

set -e

APP_NAME="SerialInput"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXE_PATH="$SCRIPT_DIR/SerialInput"

echo "======================================"
echo "  $APP_NAME 卸载程序"
echo "======================================"
echo ""

REMOVED=false

# 卸载 systemd 用户服务
SYSTEMD_SERVICE="$HOME/.config/systemd/user/serialinput.service"
if [ -f "$SYSTEMD_SERVICE" ]; then
    echo "正在卸载 systemd 用户服务..."
    systemctl --user stop serialinput.service 2>/dev/null || true
    systemctl --user disable serialinput.service 2>/dev/null || true
    rm -f "$SYSTEMD_SERVICE"
    systemctl --user daemon-reload
    echo "✓ systemd 用户服务已卸载"
    REMOVED=true
fi

# 卸载 .desktop 文件
DESKTOP_FILE="$HOME/.config/autostart/$APP_NAME.desktop"
if [ -f "$DESKTOP_FILE" ]; then
    echo "正在卸载 .desktop 自启动..."
    rm -f "$DESKTOP_FILE"
    echo "✓ .desktop 自启动已卸载"
    REMOVED=true
fi

# 使用程序自带的卸载功能
if [ -f "$EXE_PATH" ] && [ -x "$EXE_PATH" ]; then
    echo "正在运行程序的卸载功能..."
    "$EXE_PATH" --uninstall 2>/dev/null || true
fi

if [ "$REMOVED" = true ]; then
    echo ""
    echo "======================================"
    echo "  卸载完成！"
    echo "======================================"
else
    echo ""
    echo "未找到已安装的自启动项"
fi

echo ""
