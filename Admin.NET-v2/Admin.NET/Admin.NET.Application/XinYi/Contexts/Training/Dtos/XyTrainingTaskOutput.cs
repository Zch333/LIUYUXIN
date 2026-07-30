namespace Admin.NET.Application;

/// <summary>
/// 训练任务信息输出 DTO。
/// 前端训练引擎所需的训练任务配置参数。
/// 📘 语法：DTO 只包含前端需要的数据字段，避免暴露数据库实体中的敏感或无关字段。
/// </summary>
public class XyTrainingTaskOutput
{
    /// <summary>训练任务 Id</summary>
    public long TaskId { get; set; }
    /// <summary>任务展示名称</summary>
    public string TaskName { get; set; }
    /// <summary>任务类型（前端据此加载对应的训练引擎组件）</summary>
    public XyTaskTypeEnum TaskType { get; set; }
    /// <summary>前端交互逻辑版本号</summary>
    public string Version { get; set; }
    /// <summary>基础训练参数 JSON（如刺激呈现时间、Trial 数量等）</summary>
    public string ParamsJson { get; set; }
    /// <summary>自适应难度规则 JSON</summary>
    public string DifficultyRuleJson { get; set; }
}
