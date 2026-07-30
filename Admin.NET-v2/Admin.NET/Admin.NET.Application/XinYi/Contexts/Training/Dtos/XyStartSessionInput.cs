namespace Admin.NET.Application;

/// <summary>
/// 学生端开始一次新训练 Session 的输入 DTO。
/// 🧠 业务含义：前端通过提供 TaskId 或 TaskType 来启动一个特定类型的训练任务。
/// 系统会创建 Session 记录并返回会话令牌供后续 Trial 上传验签。
/// </summary>
public sealed record XyStartSessionInput
{
    /// <summary>要启动的训练任务 Id（可为空，如果传空则通过 TaskType 查找今日计划任务）</summary>
    public long? TaskId { get; set; }

    /// <summary>要启动的训练任务类型（当 TaskId 为空时用于匹配今日计划中的任务）</summary>
    public XyTaskTypeEnum TaskType { get; set; }
}