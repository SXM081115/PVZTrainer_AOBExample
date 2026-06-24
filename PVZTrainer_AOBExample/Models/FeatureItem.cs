using MemoryAOB.Models;

namespace PVZTrainer_AOBExample.Models;

/// <summary>
/// 单个修改功能的定义 —— 直接包含 AOBInfo，不再镜像映射字段。
/// 新增功能时在 Env 静态类中创建 FeatureItem 实例即可，无需改动框架代码。
/// </summary>
public class FeatureItem
{
    /// <summary>完整的 AOB 特征码与注入信息</summary>
    public AOBInfo AOBInfo { get; init; } = null!;

    /// <summary>当前是否已启用</summary>
    public bool IsEnabled { get; set; }
}
