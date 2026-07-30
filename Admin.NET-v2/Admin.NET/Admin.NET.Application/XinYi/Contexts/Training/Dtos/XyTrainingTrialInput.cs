namespace Admin.NET.Application;

/// <summary>
/// 学生端上传单个 Trial 数据的输入 DTO。
/// 与 XyTrainingTrial 实体字段一一对应，但以 Input 后缀区分。
/// 🧠 业务含义：前端将每个 Trial 的毫秒级行为数据打包上传，
/// 后端进行完整性校验和有效性评估（XyTrialValidity.Evaluate）后再持久化。
/// 📘 语法：前端传参使用 JSON 序列化，后端自动绑定到该 DTO。
/// </summary>
public class XyTrainingTrialInput
{
    /// <summary>训练任务 Id（可选，与 Session 级 TaskId 一致则不必传）</summary>
    public long? TaskId { get; set; }
    /// <summary>该 Trial 在 Session 中的序号（零基索引）</summary>
    public int TrialIndex { get; set; }
    /// <summary>Trial 类型：练习（Practice）/ 正式测验（Test）</summary>
    public string TrialType { get; set; }
    /// <summary>刺激材料 Id</summary>
    public long? StimulusId { get; set; }
    /// <summary>当前 Trial 难度阶梯</summary>
    public string DifficultyLevel { get; set; }
    /// <summary>刺激类型：Target / Non-Target</summary>
    public string StimulusType { get; set; }
    /// <summary>刺激内容快照</summary>
    public string StimulusContent { get; set; }
    /// <summary>刺激载荷 JSON（扩展属性）</summary>
    public string StimulusPayloadJson { get; set; }
    /// <summary>计划刺激呈现时间（performance.now）</summary>
    public double ScheduledShowTime { get; set; }
    /// <summary>实际刺激呈现时间（performance.now）</summary>
    public double ActualShowTime { get; set; }
    /// <summary>渲染时间误差（ms）</summary>
    public double TimingErrorMs { get; set; }
    /// <summary>按键响应时间戳</summary>
    public double ResponseTime { get; set; }
    /// <summary>反应时（ms）</summary>
    public double ReactionTimeMs { get; set; }
    /// <summary>按键代码（如 KeyJ、Space）</summary>
    public string KeyPressed { get; set; }
    /// <summary>是否正确</summary>
    public bool IsCorrect { get; set; }
    /// <summary>是否超时未应答</summary>
    public bool IsTimeout { get; set; }
    /// <summary>是否有失焦事件</summary>
    public bool IsFocusLost { get; set; }
    /// <summary>页面是否被隐藏</summary>
    public bool IsVisibilityHidden { get; set; }
    /// <summary>是否退出全屏</summary>
    public bool IsFullscreenExit { get; set; }
    /// <summary>是否为长帧（卡顿）</summary>
    public bool IsLongFrame { get; set; }
    /// <summary>是否有效 Trial</summary>
    public bool IsValidTrial { get; set; } = true;
    /// <summary>无效原因</summary>
    public string InvalidReason { get; set; }
}
