using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Windows;
using PVZTrainer_AOBExample.Services;

namespace PVZTrainer_AOBExample;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 初始化 Trace 监听器，Debug/Trace 输出在 IDE 输出窗口可见
        Trace.Listeners.Add(new DefaultTraceListener());

        TraceService.Info("===== PVZTrainer 启动 =====");
        TraceService.Info($"目标进程: {Env.ProcessName}");
        TraceService.Info($"功能数量: 1 (NoCD)");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        TraceService.Info("===== PVZTrainer 退出 =====");
        base.OnExit(e);
    }
}
