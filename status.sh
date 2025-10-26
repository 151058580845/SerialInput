#!/bin/bash
# status.sh - 检查 Serial Input 服务状态

echo "======================================"
echo "Serial Input 服务状态检查"
echo "======================================"
echo ""

# 获取脚本所在目录
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXE_NAME="SerialInput"
EXE_PATH="$SCRIPT_DIR/$EXE_NAME"

# 检查可执行文件是否存在
if [ -f "$EXE_PATH" ]; then
    echo "程序路径: $EXE_PATH"
    "$EXE_PATH" --status
else
    echo "错误: 找不到可执行文件 $EXE_NAME"
    echo "路径: $EXE_PATH"
fi

echo ""
echo "检查进程状态..."
if pgrep -f "$EXE_NAME" > /dev/null; then
    echo "服务运行状态: 正在运行"
    echo "进程信息:"
    ps aux | grep "$EXE_NAME" | grep -v grep
else
    echo "服务运行状态: 未运行"
fi

echo ""
echo "检查自启动配置..."
AUTOSTART_FILE="$HOME/.config/autostart/SerialInput.desktop"
if [ -f "$AUTOSTART_FILE" ]; then
    echo "自启动状态: 已启用"
    echo "配置文件: $AUTOSTART_FILE"
else
    echo "自启动状态: 未启用"
fi

echo ""
echo "======================================"
