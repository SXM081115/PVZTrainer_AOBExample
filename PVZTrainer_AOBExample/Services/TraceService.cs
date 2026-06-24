using System.Collections.ObjectModel;

namespace PVZTrainer_AOBExample.Services;

/// <summary>
/// 全局控制台追踪/错误模块 —— 统一输出 Debug 信息，追踪所有内存操作日志。
///
/// 用法：
///   TraceService.Info("扫描开始");
///   TraceService.Error("注入失败", ex);
/// </summary>
public static class TraceService
{
    // =========================================================================
    //  级别
    // =========================================================================

    public enum Level
    {
        Debug,
        Info,
        Warning,
        Error
    }

    // =========================================================================
    //  单条日志
    // =========================================================================

    public record LogEntry(
        DateTime Timestamp,
        Level Level,
        string Message,
        string? Detail = null)
    {
        public string LevelTag => Level switch
        {
            Level.Debug => "[DBG]",
            Level.Info => "[INF]",
            Level.Warning => "[WRN]",
            Level.Error => "[ERR]",
            _ => "[???]"
        };

        public override string ToString()
            => $"{Timestamp:HH:mm:ss.fff} {LevelTag} {Message}" +
               (Detail != null ? $" | {Detail}" : "");
    }

    // =========================================================================
    //  存储
    // =========================================================================

    /// <summary>全部日志（最近 N 条，避免无限增长）</summary>
    public static readonly ObservableCollection<LogEntry> Logged = new();

    /// <summary>仅 Error 级别日志</summary>
    public static readonly ObservableCollection<LogEntry> Errors = new();

    /// <summary>最多保留条数</summary>
    public const int MaxEntries = 500;

    // =========================================================================
    //  事件（UI 订阅）
    // =========================================================================

    /// <summary>新日志产生时触发</summary>
    public static event EventHandler<LogEntry>? LoggedEntry;

    /// <summary>新错误产生时触发</summary>
    public static event EventHandler<LogEntry>? ErrorOccurred;

    // =========================================================================
    //  核心写入
    // =========================================================================

    private static void Write(Level level, string message, string? detail = null)
    {
        var entry = new LogEntry(DateTime.Now, level, message, detail);

        // 存入集合
        Logged.Add(entry);
        if (level == Level.Error)
            Errors.Add(entry);

        // 裁剪
        while (Logged.Count > MaxEntries) Logged.RemoveAt(0);
        while (Errors.Count > MaxEntries) Errors.RemoveAt(0);

        // 输出到 Console（终端可见）、Debug、Trace
        var line = entry.ToString();
        Console.WriteLine(line);
        System.Diagnostics.Debug.WriteLine(line);
        System.Diagnostics.Trace.WriteLine(line);

        // 通知订阅者
        LoggedEntry?.Invoke(null, entry);
        if (level == Level.Error)
            ErrorOccurred?.Invoke(null, entry);
    }

    // =========================================================================
    //  公开方法
    // =========================================================================

    public static void Debug(string message, string? detail = null)
        => Write(Level.Debug, message, detail);

    public static void Info(string message, string? detail = null)
        => Write(Level.Info, message, detail);

    public static void Warning(string message, string? detail = null)
        => Write(Level.Warning, message, detail);

    public static void Error(string message, string? detail = null)
        => Write(Level.Error, message, detail);

    public static void Error(string message, Exception ex)
        => Write(Level.Error, message, $"{ex.GetType().Name}: {ex.Message}");

    // =========================================================================
    //  MemoryAOB 事件订阅辅助
    // =========================================================================

    /// <summary>
    /// 订阅 AOBScanner 的全部事件，将其输出路由到 TraceService。
    /// </summary>
    public static MemoryAOB.Engine.AOBScanner Instrument(this MemoryAOB.Engine.AOBScanner scanner)
    {
        scanner.ProgressChanged += (_, e) =>
        {
            if (e.Success)
                Info($"AOB 扫描成功",
                    $"功能={e.Pattern.Name} 地址=0x{e.FoundAddress:X}");
            else
                Warning($"AOB 扫描失败",
                    $"功能={e.Pattern.Name} 未找到特征码地址");
        };

        scanner.ErrorOccurred += (_, msg) =>
            Error($"AOB 扫描异常", msg);

        return scanner;
    }

    /// <summary>
    /// 订阅 AOBInjector 的全部事件，将其输出路由到 TraceService。
    /// </summary>
    public static MemoryAOB.Engine.AOBInjector Instrument(this MemoryAOB.Engine.AOBInjector injector)
    {
        injector.StatusChanged += (_, msg) =>
            Info($"注入器状态", msg);

        injector.ErrorOccurred += (_, msg) =>
            Error($"注入器错误", msg);

        return injector;
    }
}
