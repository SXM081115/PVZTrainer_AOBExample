using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;

namespace PVZTrainer_AOBExample;

/// <summary>
/// 自定义窗口模板基类 —— 自带暗色主题自绘标题栏。
/// 新建窗口时继承此类即可获得统一的自绘标题栏外观。
/// </summary>
public class TemplateWindow : Window
{
    private Grid _contentHost = null!;
    private TextBlock _titleText = null!;
    private Button _maxRestoreButton = null!;
    private Border _outerBorder = null!;
    private TextBlock _statusText = null!;
    private Border _statusBar = null!;
    private bool _loaded;

    public TemplateWindow()
    {
        // -------- 窗口基本设置 --------
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ResizeMode = ResizeMode.CanResizeWithGrip;
        Background = Brushes.Transparent;
        MinHeight = 200;
        MinWidth = 400;

        // -------- WindowChrome（保留原生窗口行为） --------
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false,
        });

        // -------- 构建整个视觉树（暂不赋值给 Content） --------
        BuildVisualTree();

        // -------- 在 Loaded 时将 XAML 内容移入 _contentHost --------
        Loaded += OnFirstLoaded;

        // -------- 监听窗口状态变化 --------
        StateChanged += (_, _) => UpdateMaxRestoreButton();
        UpdateMaxRestoreButton();
    }

    // ===========================================================================
    //  Loaded 回调：把 XAML 中写的子元素从 Content 移入真正的视觉树
    // ===========================================================================

    private void OnFirstLoaded(object sender, RoutedEventArgs e)
    {
        if (_loaded) return;
        _loaded = true;
        Loaded -= OnFirstLoaded;
        
        var userContent = Content;
        Content = null;                    // 解除 userContent 的逻辑父子关系
        Content = _outerBorder;            // 换上完整的 chrome 视觉树
        if (userContent is UIElement element)
        {
            _contentHost.Children.Add(element);
        }
    }

    // ===========================================================================
    //  视觉树构建
    // ===========================================================================

    private void BuildVisualTree()
    {
        var resources = Application.Current.Resources;

        _outerBorder = new Border
        {
            Background = (Brush)resources["主背景色"],
            BorderBrush = (Brush)resources["通用前景色"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(0),
        };

        var rootGrid = new Grid();
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // ---- 标题栏 ----
        var titleBar = BuildTitleBar(resources);
        Grid.SetRow(titleBar, 0);
        rootGrid.Children.Add(titleBar);

        // ---- 分隔线 ----
        var separator = new Border
        {
            Background = (Brush)resources["通用前景色"],
            Opacity = 0.4,
        };
        Grid.SetRow(separator, 1);
        rootGrid.Children.Add(separator);

        // ---- 内容宿主（用户内容注入到这里） ----
        _contentHost = new Grid
        {
            Background = (Brush)resources["通用背景色"],
        };
        Grid.SetRow(_contentHost, 2);
        rootGrid.Children.Add(_contentHost);

        // ---- 状态栏 ----
        _statusBar = new Border
        {
            Background = (Brush)resources["主背景色"],
            BorderBrush = (Brush)resources["通用前景色"],
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(12, 3, 12, 3),
        };
        _statusText = new TextBlock
        {
            Text = "就绪",
            Foreground = (Brush)resources["通用文本色"],
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _statusBar.Child = _statusText;
        Grid.SetRow(_statusBar, 3);
        rootGrid.Children.Add(_statusBar);

        _outerBorder.Child = rootGrid;
    }

    private Grid BuildTitleBar(ResourceDictionary resources)
    {
        var titleBar = new Grid
        {
            Background = (Brush)resources["主背景色"],
        };
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        titleBar.MouseLeftButtonDown += TitleBar_MouseLeftButtonDown;

        // ---- 窗口标题（左对齐，无图标） ----
        _titleText = new TextBlock
        {
            Text = Title,
            Foreground = (Brush)resources["通用文本色"],
            FontSize = 13,
            FontWeight = FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            IsHitTestVisible = false,
        };
        Grid.SetColumn(_titleText, 0);
        titleBar.Children.Add(_titleText);

        // ---- 控制按钮面板 ----
        var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal };
        Grid.SetColumn(buttonPanel, 1);

        var minBtn = new Button
        {
            Style = (Style)resources["WindowMinimizeButtonStyle"],
            ToolTip = "最小化",
        };
        minBtn.Click += (_, _) => WindowState = WindowState.Minimized;
        buttonPanel.Children.Add(minBtn);

        _maxRestoreButton = new Button
        {
            Style = (Style)resources["WindowMaximizeButtonStyle"],
            ToolTip = "最大化",
        };
        _maxRestoreButton.Click += (_, _) => ToggleMaximize();
        buttonPanel.Children.Add(_maxRestoreButton);

        var closeBtn = new Button
        {
            Style = (Style)resources["WindowCloseButtonStyle"],
            Content = "✕",
            ToolTip = "关闭",
        };
        closeBtn.Click += (_, _) => Close();
        buttonPanel.Children.Add(closeBtn);

        titleBar.Children.Add(buttonPanel);
        return titleBar;
    }

    // ===========================================================================
    //  标题栏交互
    // ===========================================================================

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
        }
        else
        {
            if (WindowState == WindowState.Maximized)
            {
                var point = e.GetPosition(this);
                WindowState = WindowState.Normal;
                Left = point.X - ActualWidth / 2;
                Top = point.Y - 16;
                DragMove();
            }
            else
            {
                try { DragMove(); } catch { /* 忽略 */ }
            }
        }
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void UpdateMaxRestoreButton()
    {
        if (_maxRestoreButton == null) return;
        if (WindowState == WindowState.Maximized)
        {
            _maxRestoreButton.Content = "❐";
            _maxRestoreButton.ToolTip = "还原";
        }
        else
        {
            _maxRestoreButton.Content = "□";
            _maxRestoreButton.ToolTip = "最大化";
        }
    }

    // ===========================================================================
    //  Title 属性同步
    // ===========================================================================

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == TitleProperty && _titleText != null)
        {
            _titleText.Text = (string)e.NewValue;
        }
    }

    // ===========================================================================
    //  状态栏
    // ===========================================================================

    /// <summary>
    /// 更新状态栏文本和颜色。
    /// </summary>
    public void SetStatus(string text, Brush? foreground = null)
    {
        if (!CheckAccess())
        {
            Dispatcher.Invoke(() => SetStatus(text, foreground));
            return;
        }

        if (_statusText != null)
        {
            _statusText.Text = text;
            if (foreground != null)
                _statusText.Foreground = foreground;
        }
    }
}
