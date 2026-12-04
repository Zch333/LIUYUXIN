using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训干预与认知训练任务实体（XyTrainingTask）。
/// 用于定义各种训练（如 N-back、Stroop、SpatialSpan、DigitBackward）的前端交互参数与算法参数。
/// 🧠 业务含义：每个训练任务定义了"做什么"——刺激类型、呈现时间、自适应难度规则等。
/// 📘 语法：EntityBaseTenantOrgDel 是 Admin.NET 框架的基类，包含 Id、租户、组织、软删除等通用字段。
/// 每个训练任务可被多个训练计划引用（通过 XyTrainingPlanItem 关联）。
/// </summary>
[SugarTable("xy_training_task", "心忆轻训训练任务表")]
public class XyTrainingTask : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 任务名称，如"双维N-back数字训练"
    /// 🧠 业务含义：前端展示给被试看的任务名称，需用中性、非诊断化表述。
    /// 📘 语法：[Required] 是 System.ComponentModel.DataAnnotations 的数据注解，用于模型验证非空约束。
    /// [MaxLength(128)] 限制数据库字段最大长度为 128 字符。
    /// </summary>
    [SugarColumn(ColumnDescription = "任务名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 认知任务类型，标识具体的交互逻辑（如 NBack、EmotionalStroop、SpatialSpan、DigitBackward、EmotionLog、ControlReading）。
    /// 🧠 业务含义：任务类型决定了前端渲染何种实验范式界面和后端如何计算难度推荐。
    /// 📘 语法：XyTaskTypeEnum 是枚举类型，存储为数据库中的整数。
    /// </summary>
    [SugarColumn(ColumnDescription = "任务类型")]
    public XyTaskTypeEnum TaskType { get; set; }

    /// <summary>
    /// 训练任务前端展示与交互的版本号。
    /// 用于追踪前端训练引擎的迭代，确保后端配置与前端版本匹配。
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [MaxLength(32)]
    public string Version { get; set; }

    /// <summary>
    /// 基础训练参数 JSON（如反应限时、刺激呈现时间、练习 Trial 数量等）。
    /// 📘 语法：ColumnDataType = "text" 表示数据库使用 text 类型存储长文本 JSON。
    /// IsNullable = true 表示该字段允许为空。
    /// </summary>
    [SugarColumn(ColumnDescription = "任务参数JSON", ColumnDataType = "text", IsNullable = true)]
    public string ParamsJson { get; set; }

    /// <summary>
    /// 难度阶梯与动态自适应算法规则 JSON，如正确率 > 90% 升阶、&lt; 75% 降阶。
    /// 🧠 业务含义：自适应训练是工作记忆训练的核心机制——根据被试实时表现动态调整难度，
    /// 使训练始终处于"挑战但可达"的最优学习区（Goldilocks zone）。
    /// 📘 语法：JsonElement 或第三方库解析，存储为 text 字段以支持非结构化配置。
    /// </summary>
    [SugarColumn(ColumnDescription = "难度规则JSON", ColumnDataType = "text", IsNullable = true)]
    public string DifficultyRuleJson { get; set; }

    /// <summary>
    /// 该任务是否可用。
    /// 🧠 业务含义：软启用/禁用控制，无需修改代码即可控制某个训练任务是否对学生开放。
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}
