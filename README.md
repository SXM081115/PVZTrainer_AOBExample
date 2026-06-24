# PVZ Trainer — AOB Example

基于 AOB（Array of Bytes）特征码扫描与内存注入的 **植物大战僵尸** 修改器，使用 WPF + .NET 8.0 构建。

## 功能

| 功能 | 说明 |
|------|------|
| **NoCD** | 植物无冷却，种下即可再次种植 |
| **TreeGrowPro** | 智慧树瞬间长至最大高度 |

> 扩展新功能只需在 `Env.cs` 中注册 `FeatureItem` 并添加 CheckBox 即可，无需修改框架代码。

## 架构

```
PVZTrainer_AOBExample/
├── Models/
│   └── FeatureItem.cs        # 单个修改功能的定义（含 AOBInfo）
├── Services/
│   ├── FeatureService.cs     # AOB 扫描 / 注入 / 恢复引擎
│   ├── TraceService.cs       # 日志追踪（输出到 Debug 控制台）
│   └── StatusHelper.cs       # 状态栏辅助
├── Env.cs                    # 全局配置：进程名、功能注册表
├── MainWindow.xaml(.cs)      # 主界面 — 功能开关 & 状态栏
├── TemplateWindow.cs         # 窗口模板（状态栏基类）
├── App.xaml(.cs)             # 应用入口
└── AssemblyInfo.cs           # 程序集信息
```

### 工作流程

1. 启动后每 1.5s 轮询 `PlantsVsZombies.exe` 进程
2. 进程存在 → 自动附加，CheckBox 变为可用
3. 勾选功能 → AOB 扫描特征码 → 注入修改代码 → 生效
4. 取消勾选 → 恢复原始代码；进程退出时自动恢复全部修改

## 技术栈

- **.NET 8.0** (win-x86, WPF)
- **Memory.dll** — 进程内存读写
- **MemoryAOB** — AOB 特征码扫描与注入引擎

## 构建

1. 确保安装了 [.NET 8.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
2. 确保 `MemoryAOB.dll` 引用路径有效（见 `.csproj`）
3. 使用 Rider / Visual Studio 打开 `PVZTrainer_AOBExample.sln`
4. 选择 `Debug | win-x86` 配置，生成并运行

```bash
dotnet build -c Debug -r win-x86
```

## 使用

1. 启动游戏 `PlantsVsZombies.exe`
2. 运行本修改器（**以管理员身份**，内存操作需要管理员权限）
3. 界面检测到游戏进程后，勾选需要的功能即可

## 协议

[MIT](LICENSE)
