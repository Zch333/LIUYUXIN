namespace Admin.NET.Application;

/// <summary>
/// 管理端训练任务列表输出 DTO。
/// 在管理后台展示已配置的训练任务定义（如 N-back、情绪Stroop等认知训练范式）。
/// </summary>
public class XyAdminTaskOutput
{
    public long Id { get; set; }
    /// <summary>任务名称，如"情绪3-back""中性Stroop"</summary>
    public string Name { get; set; }
    /// <summary>任务类型枚举，如 NBack、Stroop、DualTask 等</summary>
    /// <remarks>
    /// 🧪 认知训练范式简介：
    /// - NBack：工作记忆更新任务，要求被试判断当前刺激是否与 N 个前的一致
    /// - Stroop：抑制控制任务，通过字义与字体颜色的冲突测量执行功能
    /// - DualTask：双任务训练，同时训练工作记忆和注意力
    /// </remarks>
    public XyTaskTypeEnum TaskType { get; set; }
    /// <summary>任务配置版本号</summary>
    public string Version { get; set; }
    /// <summary>是否启用</summary>
    public bool IsEnabled { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
}
