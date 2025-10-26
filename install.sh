#!/bin/bash

# SerialInput 安装脚本 - Linux
# 此脚本会将应用设置为开机自启

set -e

APP_NAME="SerialInput"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
EXE_PATH="$SCRIPT_DIR/SerialInput"

echo "======================================"
echo "  $APP_NAME 安装程序"
echo "======================================"
echo ""

# 检查可执行文件是否存在
if [ ! -f "$EXE_PATH" ]; then
    echo "错误: 找不到 $EXE_PATH"
    exit 1
fi

# 确保可执行权限
chmod +x "$EXE_PATH"

echo "检测到的操作系统: $(uname -s)"
echo "可执行文件路径: $EXE_PATH"
echo ""

# 提示用户选择安装方式
echo "请选择安装方式:"
echo "1) systemd 用户服务 (推荐，仅当前用户，需要 systemd 支持)"
echo "2) .desktop 自启动 (兼容模式，仅当前用户)"
echo "3) 直接运行程序的自动安装功能"
echo ""
read -p "请输入选项 (1-3, 默认: 1): " choice
choice=${choice:-1}

case $choice in
    1)
        echo ""
        echo "正在安装 systemd 用户服务..."
        
        # 创建 systemd 用户目录
        SYSTEMD_USER_DIR="$HOME/.config/systemd/user"
        mkdir -p "$SYSTEMD_USER_DIR"
        
        # 创建服务文件
        SERVICE_FILE="$SYSTEMD_USER_DIR/serialinput.service"
        cat > "$SERVICE_FILE" << EOF
[Unit]
Description=Serial Input Service
Documentation=Serial communication service for clipboard and keyboard input
After=graphical.target
Wants=graphical.target

[Service]
Type=simple
Restart=always
RestartSec=5
ExecStart=$EXE_PATH
WorkingDirectory=$SCRIPT_DIR
Environment=DOTNET_ENVIRONMENT=Production
Environment=DISPLAY=:0

[Install]
WantedBy=default.target
EOF
        
        echo "服务文件已创建: $SERVICE_FILE"
        
        # 重载 systemd 配置
        systemctl --user daemon-reload
        
        # 启用并启动服务
        systemctl --user enable serialinput.service
        systemctl --user start serialinput.service
        
        # 启用 linger（允许用户服务在没有登录会话时运行）
        if command -v loginctl &> /dev/null; then
            loginctl enable-linger "$USER" 2>/dev/null || true
        fi
        
        echo "✓ systemd 用户服务安装成功！"
        echo ""
        echo "管理命令:"
        echo "  查看状态: systemctl --user status serialinput.service"
        echo "  停止服务: systemctl --user stop serialinput.service"
        echo "  启动服务: systemctl --user start serialinput.service"
        echo "  查看日志: journalctl --user -u serialinput.service -f"
        ;;
        
    2)
        echo ""
        echo "正在安装 .desktop 自启动..."
        
        # 创建 autostart 目录
        AUTOSTART_DIR="$HOME/.config/autostart"
        mkdir -p "$AUTOSTART_DIR"
        
        # 创建 .desktop 文件
        DESKTOP_FILE="$AUTOSTART_DIR/$APP_NAME.desktop"
        cat > "$DESKTOP_FILE" << EOF
[Desktop Entry]
Type=Application
Name=$APP_NAME
Exec="$EXE_PATH"
Terminal=false
X-GNOME-Autostart-enabled=true
EOF
        
        chmod +x "$DESKTOP_FILE"
        
        echo "✓ .desktop 自启动安装成功！"
        echo "Desktop 文件位置: $DESKTOP_FILE"
        ;;
        
    3)
        echo ""
        echo "正在运行程序的自动安装功能..."
        "$EXE_PATH" --install
        ;;
        
    *)
        echo "无效的选项"
        exit 1
        ;;
esac

echo ""
echo "======================================"
echo "  安装完成！"
echo "======================================"
echo ""
echo "提示:"
echo "- 应用将在系统启动时自动运行"
echo "- 运行 '$EXE_PATH --status' 查看状态"
echo "- 运行 '$SCRIPT_DIR/uninstall.sh' 卸载"
echo ""
