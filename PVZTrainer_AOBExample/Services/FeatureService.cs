using System.Diagnostics;
using System.IO;
using MemoryAOB.Engine;
using MemoryAOB.Models;
using PVZTrainer_AOBExample.Models;

namespace PVZTrainer_AOBExample.Services;

/// <summary>
/// 功能执行服务 —— 负责 AOB 扫描、功能启用/禁用的核心引擎。
/// 封装了 AOBScanner + AOBInjector，对外提供简洁的 ToggleFeatureAsync 接口。
/// 所有内存操作集中在此处，保持 UI 层干净。
/// </summary>
public class FeatureService
{
    private readonly AOBScanner _scanner;
    private readonly AOBInjector _injector;

    /// <summary>
    /// 缓存已扫描到的 AOBTask，按功能名称索引。
    /// 避免重复扫描：同一功能首次扫描后缓存结果，后续切换直接复用。
    /// </summary>
    private readonly Dictionary<string, AOBTask> _taskCache = new();

    public FeatureService()
    {
        // 创建并注入 TraceService 事件监听，所有扫描/注入日志自动输出到 Debug 控制台
        _scanner = new AOBScanner().Instrument();
        _injector = new AOBInjector().Instrument();

        TraceService.Info("FeatureService 初始化完成");
    }

    /// <summary>
    /// 切换功能的启用/禁用状态。
    /// 首次启用时自动扫描 AOB 特征码并缓存结果；
    /// 之后切换直接使用缓存结果，无需重新扫描。
    /// </summary>
    /// <param name="feature">要切换的功能定义</param>
    /// <param name="enable">true = 启用, false = 禁用</param>
    /// <returns>操作是否成功</returns>
    /// <exception cref="InvalidOperationException">目标进程未运行时抛出</exception>
    public async Task<bool> ToggleFeatureAsync(FeatureItem feature, bool enable)
    {
        TraceService.Debug($"ToggleFeatureAsync 调用: name={feature.AOBInfo.Name} enable={enable}");

        if (!IsProcessRunning())
        {
            TraceService.Warning($"切换失败: 进程 {Env.ProcessName} 未运行");
            throw new InvalidOperationException($"进程 \"{Env.ProcessName}\" 未运行，请先启动游戏。");
        }

        return enable
            ? await EnableAsync(feature)
            : Disable(feature);
    }

    /// <summary>
    /// 检查目标进程是否正在运行
    /// </summary>
    public bool IsProcessRunning()
    {
        var running = Process.GetProcessesByName(
            Path.GetFileNameWithoutExtension(Env.ProcessName)).Length > 0;
        return running;
    }

    // =========================================================================
    //  内部实现
    // =========================================================================

    /// <summary>
    /// 启用功能：扫描特征码（或复用缓存），注入。
    /// </summary>
    private async Task<bool> EnableAsync(FeatureItem feature)
    {
        // 已启用则跳过
        if (feature.IsEnabled)
        {
            TraceService.Debug($"功能 \"{feature.AOBInfo.Name}\" 已启用，跳过");
            return true;
        }

        // 已有缓存结果，直接重新应用
        if (_taskCache.TryGetValue(feature.AOBInfo.Name, out var cached))
        {
            TraceService.Info($"复用缓存 → 注入 \"{feature.AOBInfo.Name}\"");
            var ok = _injector.ApplyTask(cached);
            if (ok)
            {
                feature.IsEnabled = true;
                TraceService.Info($"注入成功 \"{feature.AOBInfo.Name}\"");
            }
            else
            {
                TraceService.Error($"注入失败 \"{feature.AOBInfo.Name}\" (ApplyTask 返回 false)");
            }
            return ok;
        }

        // 首次启用：扫描 → 缓存 → 应用
        TraceService.Info($"首次启用，开始 AOB 扫描 \"{feature.AOBInfo.Name}\"...");
        var results = await _scanner.ScanAsync(
            Env.ProcessName,
            new List<AOBInfo> { feature.AOBInfo });

        if (results == null || results.Count == 0)
        {
            TraceService.Error($"扫描失败 \"{feature.AOBInfo.Name}\" — 未返回结果");
            return false;
        }

        var task = results[0];
        TraceService.Info($"扫描结果缓存: name={task.AobInfo.Name} address=0x{task.AOBAdress:X}");
        _taskCache[feature.AOBInfo.Name] = task;

        TraceService.Info($"开始注入 \"{feature.AOBInfo.Name}\"...");
        var applied = _injector.ApplyTask(task);
        if (applied)
        {
            feature.IsEnabled = true;
            TraceService.Info($"注入成功 \"{feature.AOBInfo.Name}\"");
        }
        else
        {
            TraceService.Error($"注入失败 \"{feature.AOBInfo.Name}\" (ApplyTask 返回 false)");
        }
        return applied;
    }

    /// <summary>
    /// 禁用功能：恢复原始代码并释放代码洞。
    /// </summary>
    private bool Disable(FeatureItem feature)
    {
        if (!feature.IsEnabled)
        {
            TraceService.Debug($"功能 \"{feature.AOBInfo.Name}\" 未启用，跳过禁用");
            return true;
        }

        if (_taskCache.TryGetValue(feature.AOBInfo.Name, out var task))
        {
            TraceService.Info($"恢复原始代码 \"{feature.AOBInfo.Name}\"...");
            var ok = _injector.RecoverTask(task);
            if (ok)
            {
                feature.IsEnabled = false;
                TraceService.Info($"恢复成功 \"{feature.AOBInfo.Name}\"");
            }
            else
            {
                TraceService.Error($"恢复失败 \"{feature.AOBInfo.Name}\" (RecoverTask 返回 false)");
            }
            return ok;
        }

        // 无缓存视为已禁用
        TraceService.Warning($"禁用 \"{feature.AOBInfo.Name}\" 时无缓存任务，视为已禁用");
        feature.IsEnabled = false;
        return true;
    }

    /// <summary>
    /// 禁用所有已缓存的功能 —— 进程退出时调用，恢复所有已修改的内存。
    /// </summary>
    public void DisableAll()
    {
        TraceService.Info($"DisableAll 开始，共 {_taskCache.Count} 个缓存任务");
        foreach (var kvp in _taskCache)
        {
            try
            {
                _injector.RecoverTask(kvp.Value);
            }
            catch (Exception ex)
            {
                // 进程已退出时恢复操作可能失败，忽略异常
                TraceService.Warning($"恢复 \"{kvp.Key}\" 时异常 (进程可能已退出)", ex.GetType().Name);
            }
        }
        TraceService.Info("DisableAll 完成");
    }
}
