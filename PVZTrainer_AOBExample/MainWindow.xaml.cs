using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MemoryAOB.Engine;
using MemoryAOB.Models;
using PVZTrainer_AOBExample.Services;

namespace PVZTrainer_AOBExample;

public partial class MainWindow : TemplateWindow
{
    private readonly FeatureService _featureService = new();

    private readonly DispatcherTimer _attachTimer;
    private bool _wasProcessRunning;
    private const int AttachPollIntervalMs = 1500;

    public MainWindow()
    {
        InitializeComponent();

        _attachTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(AttachPollIntervalMs),
        };
        _attachTimer.Tick += OnAttachTimerTick;
        _attachTimer.Start();

        Loaded += (_, _) => CheckProcessStatus();
        TraceService.ErrorOccurred += OnTraceError;
    }

    // =========================================================================
    //  进程状态轮询
    // =========================================================================

    private void OnAttachTimerTick(object? sender, EventArgs e) => CheckProcessStatus();

    private void CheckProcessStatus()
    {
        var isRunning = _featureService.IsProcessRunning();

        if (isRunning && !_wasProcessRunning)
        {
            TraceService.Info($"进程已连接: {Env.ProcessName}");
            this.Connected();
            SetAllFeatureControlsEnabled(true);
        }
        else if (!isRunning && _wasProcessRunning)
        {
            TraceService.Info($"进程已退出: {Env.ProcessName}，恢复所有修改...");
            _featureService.DisableAll();
            foreach (var feature in Env.All)
            {
                feature.IsEnabled = false;
                var cb = FindFeatureCheckBox(feature.AOBInfo.Name);
                if (cb != null) { cb.IsChecked = false; cb.IsEnabled = false; }
            }
            this.Waiting();
        }
        else if (!isRunning && !_wasProcessRunning)
        {
            this.Waiting();
            SetAllFeatureControlsEnabled(false);
        }
        else
        {
            this.Connected();
        }

        _wasProcessRunning = isRunning;
    }

    private void SetAllFeatureControlsEnabled(bool enabled)
    {
        foreach (var feature in Env.All)
        {
            var cb = FindFeatureCheckBox(feature.AOBInfo.Name);
            if (cb != null) cb.IsEnabled = enabled;
        }
    }

    /// <summary>按命名约定查找 CheckBox：{name}CheckBox</summary>
    private CheckBox? FindFeatureCheckBox(string name)
        => FindName(name + "CheckBox") as CheckBox;

    // =========================================================================
    //  全局错误 → 状态栏
    // =========================================================================

    private void OnTraceError(object? sender, TraceService.LogEntry entry)
    {
        Dispatcher.Invoke(() => this.Error(entry.Message));
    }
    
    /// <summary>
    /// 切换功能开关 —— 通过 name 从 Env 查找 FeatureItem，执行注入/恢复。
    /// </summary>
    private async Task ToggleFeatureAsync(CheckBox cb, string featureName)
    {
        var feature = Env.FindByName(featureName);
        var enable = cb.IsChecked == true;
        cb.IsEnabled = false;

        try
        {
            this.Injecting();
            var ok = await _featureService.ToggleFeatureAsync(feature, enable);

            if (ok)
            {
                feature.IsEnabled = enable;
                this.Connected();
            }
            else if (enable)
            {
                cb.IsChecked = false;
                this.ScanFailed(feature.AOBInfo.Name);
            }
        }
        catch (InvalidOperationException ex)
        {
            TraceService.Warning("切换时进程未运行", ex.Message);
            cb.IsChecked = false;
            this.Waiting();
        }
        catch (Exception ex)
        {
            TraceService.Error($"切换 \"{feature.AOBInfo.Name}\" 异常", ex);
            cb.IsChecked = false;
            this.Error(ex.Message);
        }
        finally
        {
            cb.IsEnabled = true;
        }
    }

    // =========================================================================
    //  事件处理（每行只做转发）
    // =========================================================================

    private async void NoCDCheckBox_Changed(object sender, RoutedEventArgs e)
        => await ToggleFeatureAsync((CheckBox)sender, "NoCD");

    // 新增功能：
    // private async void XxxCheckBox_Changed(object sender, RoutedEventArgs e)
    //     => await ToggleFeatureAsync((CheckBox)sender, "Xxx");
    private async void TreeGrowProCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        var aobinfo1 = new AOBInfo()
        {
            Name = "TreeGrowPro",
            type = "功能组1",
            AOBCode = "FF 44 81 58 8B 17 83 EC 2C 8D 4C 81 58",
            AOBCodeLineByteCount = 6,
            ReCode = "FF 44 81 58 8B 17",
            FixCode = "90",
            InjectCode = "81 44 81 58 E8 03 00 00 8B 17",

        };
        var _scanner = new AOBScanner();  
        var _injector = new AOBInjector();
        var results=await _scanner.ScanAsync(Env.ProcessName,new List<AOBInfo>(){aobinfo1});
        if (results.Count == 0)
        {
            return; 
        }

        var aobtask1 = results[0];
        _injector.ApplyTask(aobtask1);
        Thread.Sleep(5000);
        _injector.RecoverTask(aobtask1);
    }
    
}
