#!/bin/bash

# SerialInput 状态检查脚本 - Linux

APP_NAME="SerialInput"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXE_PATH="$SCRIPT_DIR/SerialInput"

echo "======================================"
echo "  $APP_NAME 状态检查"
echo "======================================"
echo ""

# 检查可执行文件
if [ -f "$EXE_PATH" ]; then
    echo "✓ 可执行文件: $EXE_PATH"
else
    echo "✗ 可执行文件不存在"
fi

echo ""

# 检查自启动状态
AUTO_START=false
AUTO_START_METHOD="无"

# 检查 systemd 用户服务
SYSTEMD_SERVICE="$HOME/.config/systemd/user/serialinput.service"
if [ -f "$SYSTEMD_SERVICE" ]; then
    AUTO_START=true
    AUTO_START_METHOD="systemd 用户服务"
    
    if systemctl --user is-enabled serialinput.service &>/dev/null; then
        echo "✓ 开机自启: 已启用 (systemd 用户服务)"
    else
        echo "⚠ 开机自启: 已配置但未启用 (systemd 用户服务)"
    fi
    
    if systemctl --user is-active serialinput.service &>/dev/null; then
        echo "✓ 运行状态: 正在运行"
    else
        echo "✗ 运行状态: 未运行"
    fi
else
    # 检查 .desktop 文件
    DESKTOP_FILE="$HOME/.config/autostart/$APP_NAME.desktop"
    if [ -f "$DESKTOP_FILE" ]; then
        AUTO_START=true
        AUTO_START_METHOD=".desktop 自启动"
        echo "✓ 开机自启: 已启用 (.desktop 自启动)"
    else
        echo "✗ 开机自启: 未启用"
    fi
    
    # 检查进程是否运行
    if pgrep -f "$APP_NAME" > /dev/null 2>&1; then
        echo "✓ 运行状态: 正在运行"
    else
        echo "✗ 运行状态: 未运行"
    fi
fi

echo ""

# 检查串口设备
echo "可用串口设备:"
if ls /dev/ttyUSB* /dev/ttyACM* 2>/dev/null | head -10; then
    :
else
    echo "  未检测到串口设备"
fi

echo ""

# 使用程序自带的状态检查
if [ -f "$EXE_PATH" ] && [ -x "$EXE_PATH" ]; then
    echo "详细状态信息:"
    echo "---"
    "$EXE_PATH" --status 2>/dev/null || echo "无法获取详细状态"
fi

echo ""
echo "======================================"

# 如果是 systemd 服务，提供日志查看提示
if [ "$AUTO_START_METHOD" = "systemd 用户服务" ]; then
    echo ""
    echo "查看实时日志:"
    echo "  journalctl --user -u serialinput.service -f"
    echo ""
    echo "查看最近日志:"
    echo "  journalctl --user -u serialinput.service -n 50"
fi

echo ""
