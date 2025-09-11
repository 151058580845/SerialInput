// KeyboardSimulator.cs

using System.Runtime.InteropServices;
using System.Text;

namespace scanner;

public abstract class KeyboardSimulator
{
    #region Win32 API 声明
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
    [DllImport("user32.dll")]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);
    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();
    [DllImport("user32.dll")]
    private static extern bool EmptyClipboard();
    [DllImport("user32.dll")]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);
    [DllImport("user32.dll")]
    private static extern IntPtr GetClipboardData(uint uFormat);
    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);
    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalLock(IntPtr hMem);
    [DllImport("kernel32.dll")]
    private static extern bool GlobalUnlock(IntPtr hMem);
    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalFree(IntPtr hMem);
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")]
    private static extern short VkKeyScan(char ch);
    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);
    // 常量定义
    private const uint CF_TEXT = 1;
    private const uint CF_UNICODETEXT = 13;
    private const uint GMEM_MOVEABLE = 0x0002;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_UNICODE = 0x0004;
    
    // 虚拟键码
    private const byte VK_CONTROL = 0x11;
    private const byte VK_V = 0x56;
    private const byte VK_RETURN = 0x0D;
    private const byte VK_TAB = 0x09;
    private const byte VK_SHIFT = 0x10;
    #endregion
    /// <summary>
    /// 获取当前焦点窗口信息
    /// </summary>
    public static FocusInfo GetFocusInfo()
    {
        var info = new FocusInfo();
        
        try
        {
            IntPtr foregroundWindow = GetForegroundWindow();
            if (foregroundWindow == IntPtr.Zero)
                return info;
            // 获取窗口标题
            StringBuilder windowTitle = new StringBuilder(256);
            GetWindowText(foregroundWindow, windowTitle, windowTitle.Capacity);
            info.WindowTitle = windowTitle.ToString();
            // 获取窗口类名
            StringBuilder className = new StringBuilder(256);
            GetClassName(foregroundWindow, className, className.Capacity);
            info.WindowClassName = className.ToString();
            // 获取进程ID
            GetWindowThreadProcessId(foregroundWindow, out uint processId);
            info.ProcessId = processId;
            // 判断是否为输入控件
            info.IsInputControl = IsInputControl(info.WindowClassName, info.WindowTitle);
            return info;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"获取焦点信息失败: {ex.Message}");
            return info;
        }
    }
    /// <summary>
    /// 判断是否为输入控件
    /// </summary>
    private static bool IsInputControl(string className, string windowTitle)
    {
        string classLower = className.ToLower();
        string titleLower = windowTitle.ToLower();
        // 常见的输入控件类名
        var inputClasses = new[]
        {
            "edit", "richedit", "richedit20a", "richedit20w", "richedit50w",
            "textbox", "input", "textarea", "scintilla", "notepad",
            "wordpadclass", "opusapp", // Word
            "xlmain", // Excel
            "chrome_widgetwin_1", "chrome_renderwidgethosthwnd", // Chrome
            "mozillawindowclass", // Firefox
            "applicationframewindow", // Edge/UWP apps
            "internet explorer_server",
            "consolewindowclass", // 命令提示符
            "vscode" // VS Code
        };
        // 检查类名
        foreach (string inputClass in inputClasses)
        {
            if (classLower.Contains(inputClass))
                return true;
        }
        // 检查窗口标题中的关键词
        var inputTitles = new[]
        {
            "notepad", "记事本", "文本编辑器", "text editor",
            "word", "excel", "powerpoint", "outlook",
            "chrome", "firefox", "edge", "safari", "browser",
            "visual studio", "code", "编辑器", "editor",
            "cmd", "powershell", "terminal", "控制台"
        };
        foreach (string inputTitle in inputTitles)
        {
            if (titleLower.Contains(inputTitle))
                return true;
        }
        return false;
    }
    /// <summary>
    /// 发送文本到当前焦点控件
    /// </summary>
    public static bool SendText(string text, bool addEnter = false, bool addTab = false)
    {
        try
        {
            if (string.IsNullOrEmpty(text))
                return false;
            var focusInfo = GetFocusInfo();
            if (!focusInfo.IsInputControl)
            {
                Console.WriteLine($"当前窗口不是输入控件: {focusInfo.WindowTitle} ({focusInfo.WindowClassName})");
                return false;
            }
            Console.WriteLine($"向 [{focusInfo.WindowTitle}] 发送文本: {text}");
            // 优先使用剪贴板方式
            bool success = SendTextViaClipboard(text);
            
            // 如果剪贴板方式失败，使用Unicode按键方式
            if (!success)
            {
                success = SendTextViaUnicode(text);
            }
            if (success)
            {
                Thread.Sleep(50);
                
                // 发送回车键
                if (addEnter)
                {
                    SendKey(VK_RETURN);
                }
                
                // 发送Tab键
                if (addTab)
                {
                    SendKey(VK_TAB);
                }
            }
            return success;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"发送文本失败: {ex.Message}");
            return false;
        }
    }
    /// <summary>
    /// 通过剪贴板发送文本
    /// </summary>
    private static bool SendTextViaClipboard(string text)
    {
        IntPtr hGlobal = IntPtr.Zero;
        string? originalText = null;
        
        try
        {
            // 保存原剪贴板内容
            originalText = GetClipboardText();
            // 设置新的剪贴板内容
            if (!SetClipboardText(text))
            {
                return false;
            }
            Thread.Sleep(50);
            // 发送 Ctrl+V
            keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
            keybd_event(VK_V, 0, 0, UIntPtr.Zero);
            keybd_event(VK_V, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            Thread.Sleep(100);
            // 恢复原剪贴板内容
            if (originalText != null)
            {
                SetClipboardText(originalText);
            }
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"剪贴板操作失败: {ex.Message}");
            return false;
        }
    }
    /// <summary>
    /// 通过Unicode按键发送文本
    /// </summary>
    private static bool SendTextViaUnicode(string text)
    {
        try
        {
            foreach (char c in text)
            {
                if (c == '\r' || c == '\n')
                {
                    SendKey(VK_RETURN);
                }
                else if (c == '\t')
                {
                    SendKey(VK_TAB);
                }
                else
                {
                    SendUnicodeChar(c);
                }
                
                Thread.Sleep(10); // 小延迟确保按键被正确处理
            }
            
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Unicode按键发送失败: {ex.Message}");
            return false;
        }
    }
    /// <summary>
    /// 发送Unicode字符
    /// </summary>
    private static void SendUnicodeChar(char c)
    {
        // 使用Unicode方式发送字符
        keybd_event(0, 0, KEYEVENTF_UNICODE, (UIntPtr)c);
        keybd_event(0, 0, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP, (UIntPtr)c);
    }
    /// <summary>
    /// 发送按键
    /// </summary>
    private static void SendKey(byte vKey)
    {
        keybd_event(vKey, 0, 0, UIntPtr.Zero);
        keybd_event(vKey, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }
    /// <summary>
    /// 获取剪贴板文本
    /// </summary>
    private static string? GetClipboardText()
    {
        try
        {
            if (!OpenClipboard(IntPtr.Zero))
                return null;
            IntPtr hData = GetClipboardData(CF_UNICODETEXT);
            if (hData == IntPtr.Zero)
            {
                CloseClipboard();
                return null;
            }
            IntPtr pData = GlobalLock(hData);
            if (pData == IntPtr.Zero)
            {
                CloseClipboard();
                return null;
            }
            string text = Marshal.PtrToStringUni(pData) ?? "";
            GlobalUnlock(hData);
            CloseClipboard();
            
            return text;
        }
        catch
        {
            try { CloseClipboard(); } catch { }
            return null;
        }
    }
    /// <summary>
    /// 设置剪贴板文本
    /// </summary>
    private static bool SetClipboardText(string text)
    {
        IntPtr hGlobal = IntPtr.Zero;
        
        try
        {
            if (!OpenClipboard(IntPtr.Zero))
                return false;
            EmptyClipboard();
            byte[] bytes = Encoding.Unicode.GetBytes(text + '\0');
            hGlobal = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)bytes.Length);
            
            if (hGlobal == IntPtr.Zero)
            {
                CloseClipboard();
                return false;
            }
            IntPtr pGlobal = GlobalLock(hGlobal);
            if (pGlobal == IntPtr.Zero)
            {
                GlobalFree(hGlobal);
                CloseClipboard();
                return false;
            }
            Marshal.Copy(bytes, 0, pGlobal, bytes.Length);
            GlobalUnlock(hGlobal);
            if (SetClipboardData(CF_UNICODETEXT, hGlobal) == IntPtr.Zero)
            {
                GlobalFree(hGlobal);
                CloseClipboard();
                return false;
            }
            CloseClipboard();
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"设置剪贴板失败: {ex.Message}");
            
            if (hGlobal != IntPtr.Zero)
                GlobalFree(hGlobal);
                
            try { CloseClipboard(); } catch { }
            return false;
        }
    }
    /// <summary>
    /// 发送特殊按键
    /// </summary>
    public static void SendSpecialKey(SpecialKeys key)
    {
        byte vKey = key switch
        {
            SpecialKeys.Enter => VK_RETURN,
            SpecialKeys.Tab => VK_TAB,
            SpecialKeys.Escape => 0x1B,
            SpecialKeys.Space => 0x20,
            SpecialKeys.Backspace => 0x08,
            SpecialKeys.Delete => 0x2E,
            _ => 0
        };
        if (vKey != 0)
        {
            SendKey(vKey);
        }
    }
}
/// <summary>
/// 焦点信息类
/// </summary>
public class FocusInfo
{
    public string WindowTitle { get; set; } = "";
    public string WindowClassName { get; set; } = "";
    public uint ProcessId { get; set; }
    public bool IsInputControl { get; set; }
}
/// <summary>
/// 特殊按键枚举
/// </summary>
public enum SpecialKeys
{
    Enter,
    Tab,
    Escape,
    Space,
    Backspace,
    Delete
}