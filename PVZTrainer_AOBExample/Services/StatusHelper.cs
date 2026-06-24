using System.Windows.Media;

namespace PVZTrainer_AOBExample.Services;

/// <summary>
/// 状态栏快捷方式 —— 消除 MainWindow 中重复的 SetStatus + 内联颜色定义。
/// </summary>
public static class StatusHelper
{
    private static readonly SolidColorBrush Green  = new(Color.FromRgb(0x4E, 0xC9, 0xB0));
    private static readonly SolidColorBrush Orange = new(Color.FromRgb(0xE0, 0x8E, 0x4A));
    private static readonly SolidColorBrush Blue   = new(Color.FromRgb(0x56, 0x9C, 0xD6));
    private static readonly SolidColorBrush Red    = new(Color.FromRgb(0xE0, 0x48, 0x48));

    public static void Connected(this TemplateWindow w)
        => w.SetStatus($"已连接 - {Env.ProcessName}", Green);

    public static void Waiting(this TemplateWindow w)
        => w.SetStatus($"等待进程 - {Env.ProcessName}", Orange);

    public static void Injecting(this TemplateWindow w)
        => w.SetStatus("正在注入...", Blue);

    public static void ScanFailed(this TemplateWindow w, string name)
        => w.SetStatus($"扫描失败 - {name} 未找到 AOB", Red);

    public static void Error(this TemplateWindow w, string msg)
        => w.SetStatus($"错误: {msg}", Red);
}
