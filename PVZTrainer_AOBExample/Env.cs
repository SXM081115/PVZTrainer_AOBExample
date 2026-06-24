using MemoryAOB.Models;
using PVZTrainer_AOBExample.Models;

namespace PVZTrainer_AOBExample;

/// <summary>
/// 全局静态配置 —— 进程名、功能定义注册表。
/// </summary>
public static class Env
{
    public static string ProcessName = "PlantsVsZombies.exe";

    // =========================================================================
    //  功能定义
    // =========================================================================

    public static readonly FeatureItem NoCD = new()
    {
        AOBInfo = new AOBInfo
        {
            Name = "NoCD",
            type = "功能组1",
            AOBCode = "FF 46 24 8B 46 24 3B 46 28 7E ?? 8B C6 C7 46 24 00 00 00 00",
            AOBCodeLineByteCount = 6,
            ReCode = "FF 46 24 8B 46 24",
            FixCode = "90",
            InjectCode = "81 46 24 9F 86 01 00 8B 46 24",
        },
    };

    public static readonly FeatureItem TreeGrowPro = new()
    {
        AOBInfo = new AOBInfo()
        {
            Name = "TreeGrowPro",
            type = "功能组1",
            AOBCode = "FF 44 81 58 8B 17 83 EC 2C 8D 4C 81 58",
            AOBCodeLineByteCount = 6,
            ReCode = "FF 44 81 58 8B 17",
            FixCode = "90",
            InjectCode = "81 44 81 58 E8 03 00 00 8B 17",

        },
    };

    // =========================================================================
    //  按名称查找
    // =========================================================================

    public static readonly IReadOnlyList<FeatureItem> All;
    private static readonly Dictionary<string, FeatureItem> _byName;

    static Env()
    {
        All = new[]
        {
            NoCD,
            TreeGrowPro
            // 新增功能在此注册
        };
        _byName = All.ToDictionary(f => f.AOBInfo.Name);
    }

    /// <summary>通过 AOBInfo.Name 查找 FeatureItem</summary>
    public static FeatureItem FindByName(string name)
    {
        if (_byName.TryGetValue(name, out var feature))
            return feature;
        throw new KeyNotFoundException($"未找到功能: {name}");
    }
}
