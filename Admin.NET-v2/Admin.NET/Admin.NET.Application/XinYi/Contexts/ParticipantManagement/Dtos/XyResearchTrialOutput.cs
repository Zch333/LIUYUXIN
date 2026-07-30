namespace Admin.NET.Application;

/// <summary>
/// 科研端 Trial 明细输出 DTO。
/// 完整展示单个 Trial 的所有数据，包括刺激呈现时序、反应时、正确性
/// 以及多个质控标记（切屏、失焦、全屏退出、长帧等）。
/// </summary>
/// <remarks>
/// 🧪 Trial 数据精度说明：
/// 前端训练引擎使用 performance.now() + requestAnimationFrame 实现毫秒级精度，
/// 并记录 ScheduledShowTime（计划呈现时间）和 ActualShowTime（实际呈现时间）
/// 之间的误差（TimingErrorMs），超过阈值（>16ms）的 Trial 打上长帧标记。
/// 
/// 📘 质控标记说明：
/// - IsFocusLost：浏览器窗口或 Tab 失去焦点（用户切屏）
/// - IsVisibilityHidden：页面被隐藏（切换 Tab 或最小化）
/// - IsFullscreenExit：退出全屏模式
/// - IsLongFrame：单帧渲染耗时超过 16ms（丢帧）
/// - IsValidTrial：综合以上标记判断本 Trial 是否有效
/// </remarks>
public class XyResearchTrialOutput
{
    public long Id { get; set; }
    /// <summary>所属会话 Id</summary>
    public long SessionId { get; set; }
    /// <summary>被试 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>任务 Id</summary>
    public long TaskId { get; set; }
    /// <summary>当前 Trial 在会话中的序号（从 1 开始）</summary>
    public int TrialIndex { get; set; }
    /// <summary>Trial 类型标识（如 "target"/"non-target"/"catch"）</summary>
    public string TrialType { get; set; }
    /// <summary>关联的刺激材料 Id</summary>
    public long? StimulusId { get; set; }
    /// <summary>本次 Trial 的难度级别</summary>
    public string DifficultyLevel { get; set; }
    /// <summary>刺激类型（如 "word""image""audio"）</summary>
    public string StimulusType { get; set; }
    /// <summary>刺激内容文本</summary>
    public string StimulusContent { get; set; }
    /// <summary>刺激附加参数 JSON</summary>
    public string StimulusPayloadJson { get; set; }
    /// <summary>计划呈现时间戳（ms，相对于会话开始）</summary>
    public double ScheduledShowTime { get; set; }
    /// <summary>实际呈现时间戳（ms），由 rAF 回调记录</summary>
    public double ActualShowTime { get; set; }
    /// <summary>计划与实际呈现的时间差（ms），大于 16ms 表示丢帧</summary>
    public double TimingErrorMs { get; set; }
    /// <summary>刺激呈现持续时长（ms）</summary>
    public double ResponseTime { get; set; }
    /// <summary>被试反应时（ms），从刺激出现到按键的时间</summary>
    public double ReactionTimeMs { get; set; }
    /// <summary>被试按下的键码或键名</summary>
    public string KeyPressed { get; set; }
    /// <summary>是否正确（根据任务规则判定）</summary>
    public bool IsCorrect { get; set; }
    /// <summary>是否超时（超过最大等待时间未按键）</summary>
    public bool IsTimeout { get; set; }
    /// <summary>本 Trial 期间浏览器是否失去焦点（切屏标记）</summary>
    public bool IsFocusLost { get; set; }
    /// <summary>本 Trial 期间页面是否被隐藏</summary>
    public bool IsVisibilityHidden { get; set; }
    /// <summary>本 Trial 期间是否退出了全屏</summary>
    public bool IsFullscreenExit { get; set; }
    /// <summary>本 Trial 是否出现长帧渲染（>16ms）</summary>
    public bool IsLongFrame { get; set; }
    /// <summary>综合质控判定：本 Trial 是否有效</summary>
    public bool IsValidTrial { get; set; }
    /// <summary>若为无效 Trial，说明无效原因</summary>
    public string InvalidReason { get; set; }
    /// <summary>是否已脱敏</summary>
    public bool IsMasked { get; set; }
}
