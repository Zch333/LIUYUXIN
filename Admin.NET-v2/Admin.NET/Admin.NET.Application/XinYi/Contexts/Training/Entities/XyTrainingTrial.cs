using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训训练单次交互明细（Trial）数据实体（XyTrainingTrial）。
/// 供科研人员导出，进行毫秒级别的认知反应时和行为防作弊深度挖掘。
/// 🧠 业务含义：Trial 是认知心理学实验中的最小分析单元——一次刺激呈现 + 一次被试按键反应。
/// 所有 Trial 级数据合起来构成了一次训练 Session 的完整行为记录。
/// 每个 Trial 包含精确的毫秒级时间戳（前端通过 performance.now() 获取），
/// 反应时（ReactionTimeMs）、正确性（IsCorrect）、注意力标记（IsFocusLost 等）等核心字段，
/// 支撑科研人员进行反应时分析、正确率统计和异常行为排除。
/// 📘 语法：[SugarIndex] 声明了 SessionId+TrialIndex 的唯一组合索引，
/// 确保一个 Session 内不会出现重复的 Trial 序号。
/// 继承 EntityBaseId（仅含 Id 主键），因为 Trial 数据量大（百万级），
/// 通过 EntityBaseTenantOrgDel 会增加不必要的租户/组织字段开销。
/// </summary>
[SugarTable("xy_training_trial", "心忆轻训训练Trial明细表")]
[SugarIndex("idx_xy_training_trial_session", nameof(SessionId), OrderByType.Asc, nameof(TrialIndex), OrderByType.Asc, true)]
[SugarIndex("idx_xy_training_trial_participant", nameof(ParticipantId), OrderByType.Asc)]
public class XyTrainingTrial : EntityBaseId
{
    /// <summary>
    /// 关联的父训练 Session 主键 Id。
    /// </summary>
    [SugarColumn(ColumnDescription = "SessionId")]
    public long SessionId { get; set; }

    /// <summary>
    /// 被试档案 Id。
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 进行的训练任务 Id。
    /// </summary>
    [SugarColumn(ColumnDescription = "任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 该 Trial 在本次 Session 中的发生序号（零基索引）。
    /// 🧠 业务含义：TrialIndex 从 0 开始递增，用于还原实验时序和排列顺序。
    /// </summary>
    [SugarColumn(ColumnDescription = "Trial序号")]
    public int TrialIndex { get; set; }

    /// <summary>
    /// 试验性质划分，如"练习（Practice）"、"正式测验（Test）"。
    /// 🧠 业务含义：练习 Trial 不计入最终成绩分析，主要用于让被试熟悉任务操作。
    /// </summary>
    [SugarColumn(ColumnDescription = "Trial类型", Length = 64)]
    [MaxLength(64)]
    public string TrialType { get; set; }

    /// <summary>
    /// 关联展现的情绪刺激材料 Id（外键到 XyStimulusMaterial，可空）。
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激材料Id")]
    public long? StimulusId { get; set; }

    /// <summary>
    /// 当前 Trial 系统自适应分配的难度阶梯，如 N-back 任务中的 "2-back"。
    /// 🧠 业务含义：自适应训练的核心——系统根据被试历史表现动态调整当前 Trial 难度。
    /// 记录在此字段以便后续分析难度变化与表现的关系。
    /// </summary>
    [SugarColumn(ColumnDescription = "难度", Length = 32, IsNullable = true)]
    [MaxLength(32)]
    public string DifficultyLevel { get; set; }

    /// <summary>
    /// 刺激类型分类，如 "Target"（匹配项/目标刺激）、"Non-Target"（干扰项/非目标刺激）。
    /// 🧠 业务含义：在 N-back 任务中，Target 是指与前面第 N 个刺激相同的刺激，
    /// 被试需要对 Target 做出特定反应（如按"J"键），对 Non-Target 做出不同反应（如按"K"键）。
    /// 这一区分是分析工作记忆更新能力的关键。
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激类型", Length = 64)]
    [MaxLength(64)]
    public string StimulusType { get; set; }

    /// <summary>
    /// 刺激内容快照文案（如呈现出的英文字母 "F"，或数字 "5"）。
    /// 🧠 业务含义：记录实际呈现的刺激内容，便于后续回溯确认特定 Trial 的刺激细节。
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激内容", Length = 256, IsNullable = true)]
    [MaxLength(256)]
    public string StimulusContent { get; set; }

    /// <summary>
    /// 扩展刺激属性特征 JSON，供复杂的定制研究分析。
    /// 📘 语法：JSON 字符串存储非结构化数据，避免频繁修改数据库表结构。
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激载荷JSON", ColumnDataType = "text", IsNullable = true)]
    public string StimulusPayloadJson { get; set; }

    /// <summary>
    /// 计划刺激渲染展现毫秒级时间戳（前端本地高精度时钟，如 performance.now()）。
    /// 🧠 业务含义：前端 rAF 循环中，在 requestAnimationFrame 回调里记录"计划呈现时间"，
    /// 用于与实际渲染时间对比，计算渲染延迟。
    /// 📘 语法：double 类型可存储毫秒级高精度时间戳（典型值如 12345.678）。
    /// </summary>
    public double ScheduledShowTime { get; set; }

    /// <summary>
    /// 实际刺激渲染展现毫秒级高精度时间戳。
    /// </summary>
    public double ActualShowTime { get; set; }

    /// <summary>
    /// 渲染时间误差（实际展现时间 - 计划展现时间），心理学实验用于防作弊验证。
    /// 🧠 业务含义：如果 TimingErrorMs 过大（如 > 50ms），说明出现了渲染延迟或帧丢失，
    /// 该 Trial 的刺激呈现时机可能不可靠，应在分析中标记或排除。
    /// </summary>
    public double TimingErrorMs { get; set; }

    /// <summary>
    /// 触发按键反应的前端毫秒高精度时间戳。
    /// </summary>
    public double ResponseTime { get; set; }

    /// <summary>
    /// 反应耗时（毫秒数），心理学测查的核心数据指标。
    /// 🧠 业务含义：ReactionTimeMs 是认知心理学最核心的行为指标之一。
    /// 它反映了个体从刺激呈现到做出按键反应之间的时间差，是认知加工效率的度量。
    /// 在 N-back 任务中，更短的反应时通常意味着更好的工作记忆更新能力。
    /// </summary>
    public double ReactionTimeMs { get; set; }

    /// <summary>
    /// 被试做出的键盘或按键代码，例如 "KeyJ"、"Space"。
    /// 🧠 业务含义：记录实际按键便于后续分析按键错误模式（如按了临近键位）。
    /// </summary>
    [SugarColumn(ColumnDescription = "按键", Length = 32, IsNullable = true)]
    [MaxLength(32)]
    public string KeyPressed { get; set; }

    /// <summary>
    /// 是否回答/做出的反应正确。
    /// 🧠 业务含义：在 N-back 任务中，对 Target 正确按键 = 正确（Hit），
    /// 对 Non-Target 不按键 = 正确（Correct Rejection）。
    /// </summary>
    public bool IsCorrect { get; set; }

    /// <summary>
    /// 被试在规定时限内是否没有任何操作（未作答/超时）。
    /// 🧠 业务含义：Timeout（遗漏错误/Ommission Error）反映了注意力的短暂缺失
    /// 或者认知负荷超过了被试的当前处理能力。
    /// </summary>
    public bool IsTimeout { get; set; }

    /// <summary>
    /// 答题期间是否发生浏览器窗口失焦事件。
    /// 🧠 业务含义：Alt+Tab 切出浏览器窗口会导致刺激呈现中断，
    /// 这类 Trial 数据应标记为无效。
    /// </summary>
    public bool IsFocusLost { get; set; }

    /// <summary>
    /// 答题期间是否发生浏览器切入后台或隐藏。
    /// 🧠 业务含义：浏览器标签页隐藏（document.hidden = true）时，
    /// requestAnimationFrame 会被浏览器暂停，严重影响刺激呈现时序。
    /// </summary>
    public bool IsVisibilityHidden { get; set; }

    /// <summary>
    /// 答题期间是否擅自退出了强制全屏模式。
    /// 🧠 业务含义：全屏模式确保被试在训练期间不受其他界面元素干扰。
    /// 退出全屏可能意味着被试进行了其他操作。
    /// </summary>
    public bool IsFullscreenExit { get; set; }

    /// <summary>
    /// 该帧展现是否超过帧时间阈值（如 50ms 以上卡顿帧），可能破坏心理学阈下刺激控制。
    /// 🧠 业务含义：工作记忆训练中，某些刺激需要精确的呈现时长（如 500ms），
    /// 长帧（LongFrame）意味着该帧的渲染时间异常长，可能使刺激呈现时长偏离实验设计。
    /// </summary>
    public bool IsLongFrame { get; set; }

    /// <summary>
    /// 是否为有效科研答题记录（如发生严重切屏、作弊等会被标为无效，不纳入统计）。
    /// 🧠 业务含义：前端和协作进行多层质量校验——前端标记明显异常，后端 XyTrialValidity.Evaluate
    /// 进行最终有效性判定。无效 Trial 在科研分析中将被排除，防止低质量数据污染分析结果。
    /// 📘 语法：默认值 = true（绝大多数 Trial 是有效的），仅被显式判定为无效时置 false。
    /// </summary>
    public bool IsValidTrial { get; set; } = true;

    /// <summary>
    /// 无效作答的具体原因判定描述，如 "FocusLostCountExceeded"（失焦超标）、
    /// "ClientMarkedInvalid"（前端标记无效）、"SuspiciousRT"（可疑反应时）。
    /// 🧠 业务含义：记录具体原因以便科研人员在数据清洗时分类统计各类数据损失率。
    /// </summary>
    [SugarColumn(ColumnDescription = "无效原因", Length = 128, IsNullable = true)]
    [MaxLength(128)]
    public string InvalidReason { get; set; }
}