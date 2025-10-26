#!/bin/bash
# install.sh - Linux 用户登录自启动安装脚本
# 支持 Ubuntu, Kylin(麒麟), UOS(统信), Deepin 等系统

echo "======================================"
echo "Serial Input 用户登录自启动安装脚本"
echo "======================================"
echo ""

# 获取脚本所在目录
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXE_NAME="SerialInput"
EXE_PATH="$SCRIPT_DIR/$EXE_NAME"

# 检查可执行文件是否存在
if [ ! -f "$EXE_PATH" ]; then
    echo "错误: 找不到可执行文件 $EXE_NAME"
    echo "当前目录: $SCRIPT_DIR"
    exit 1
fi

echo "找到程序: $EXE_PATH"
echo ""

# 确保程序有执行权限
echo "设置执行权限..."
chmod +x "$EXE_PATH"

# 停止可能运行的实例
echo "停止现有服务实例..."
pkill -f "$EXE_NAME" 2>/dev/null || true
sleep 1

# 调用程序的安装命令
echo "配置用户登录自启动..."
"$EXE_PATH" --install

if [ $? -eq 0 ]; then
    echo ""
    echo "======================================"
    echo "安装成功！"
    echo "======================================"
    echo "Serial Input 服务已设置为用户登录时自动启动"
    echo "支持系统: Ubuntu, Kylin(麒麟), UOS(统信), Deepin"
    echo ""
    echo "现在启动服务..."
    "$EXE_PATH" &
    sleep 2
    echo ""
    echo "服务已在后台运行"
    echo "日志目录: ~/.local/share/SerialInput/ 或 ~/.config/SerialInput/"
    echo ""
    echo "提示:"
    echo "  - 查看状态: $EXE_PATH --status"
    echo "  - 卸载自启: ./uninstall.sh 或 $EXE_PATH --uninstall"
else
    echo ""
    echo "安装失败！"
    echo "请检查错误信息"
fi

echo ""
echo "按任意键退出..."
read -n 1 -s
