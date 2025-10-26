#!/bin/bash
# uninstall.sh - Linux 用户登录自启动卸载脚本

echo "======================================"
echo "Serial Input 用户登录自启动卸载脚本"
echo "======================================"
echo ""

# 获取脚本所在目录
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXE_NAME="SerialInput"
EXE_PATH="$SCRIPT_DIR/$EXE_NAME"

# 检查可执行文件是否存在
if [ ! -f "$EXE_PATH" ]; then
    echo "警告: 找不到可执行文件 $EXE_NAME"
    echo "尝试手动删除自启动文件..."
    
    AUTOSTART_FILE="$HOME/.config/autostart/SerialInput.desktop"
    if [ -f "$AUTOSTART_FILE" ]; then
        rm -f "$AUTOSTART_FILE"
        echo "已删除: $AUTOSTART_FILE"
    else
        echo "未找到自启动文件: $AUTOSTART_FILE"
    fi
else
    # 调用程序的卸载命令
    echo "移除用户登录自启动..."
    "$EXE_PATH" --uninstall
fi

# 停止运行的实例
echo ""
echo "停止正在运行的服务..."
pkill -f "$EXE_NAME" 2>/dev/null
sleep 1

if [ $? -eq 0 ]; then
    echo "服务已停止"
else
    echo "未找到正在运行的服务"
fi

echo ""
echo "======================================"
echo "卸载完成！"
echo "======================================"
echo ""
echo "按任意键退出..."
read -n 1 -s
