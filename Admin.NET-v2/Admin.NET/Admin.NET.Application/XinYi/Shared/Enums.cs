using System.ComponentModel;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训业务枚举定义（Enums）
// 集中定义所有业务相关的枚举类型，使用 [Description] 特性标注中文描述。
// ✅ 纯定义，不含业务逻辑。
// ============================================================================

/// <summary>
/// 心忆轻训学生/被试账号生命周期状态。
/// 🧠 业务含义：账号从创建到退役的完整状态流转：
///   PendingLogin（待首次登录）→ Enabled（正常使用）
///   → Disabled（管理员禁用）或 Locked（安全锁定）
/// 📘 C# 语法：枚举（enum）是一组命名常量的值类型。
/// 默认底层类型为 int，可以显式赋值（如 = 0, = 1）。
/// 枚举值存储为整数，比字符串更节省存储空间且性能更好。
/// [Description] 特性（Attribute）用于在运行时反射获取中文描述文本，
/// 常用于 Swagger 文档自动生成和下拉选项绑定。
/// </summary>
public enum XyAccountStatusEnum
{
    /// <summary>待首次登录：账号已创建但被试尚未登录激活</summary>
    [Description("待首次登录")]
    PendingLogin = 0,

    /// <summary>正常：被试已登录，账号状态正常</summary>
    [Description("正常")]
    Enabled = 1,

    /// <summary>禁用：管理员手动禁用，被试无法登录</summary>
    [Description("禁用")]
    Disabled = 2,

    /// <summary>锁定：安全锁定（如多次密码错误），需管理员解锁</summary>
    [Description("锁定")]
    Locked = 3
}

/// <summary>
/// 心忆轻训被试在科研项目中的生命周期状态。
/// 🧠 心理学/业务背景：被试的参与是一个有严格伦理和实验规程控制的过程。
/// 从账号开通→知情同意→基线测评→训练实施→完成/退出，每个阶段都有
/// 对应的权利责任和数据处理规则。
/// 
/// 标准流转路径：
///   PendingLogin → PendingConsent → PendingBaseline → Training → Completed
/// 异常退出路径：
///   Training → Withdrawn（被试主动退出）或 Lost（失访）
///   Training → Paused（暂停，如考试周）
///   任意状态 → Frozen（管理员冻结，处理合规问题）
/// 
/// 📘 C# 语法：[Description("xxx")] 是特性（Attribute）的应用语法，
/// 可以将元数据附加到类型/成员上。运行时用反射读取这些元数据。
/// </summary>
public enum XyParticipantStatusEnum
{
    /// <summary>待首次登录：账号已创建，被试尚未登录系统</summary>
    [Description("待首次登录")]
    PendingLogin = 0,

    /// <summary>待知情同意：已登录，但还未签署伦理要求的知情同意书</summary>
    [Description("待知情同意")]
    PendingConsent = 1,

    /// <summary>待基线测评：已签署同意书，但还未完成基线（T0）量表测评</summary>
    [Description("待基线测评")]
    PendingBaseline = 2,

    /// <summary>训练中：被试处于日常训练阶段，这是最主要的状态</summary>
    [Description("训练中")]
    Training = 3,

    /// <summary>暂停训练：被试因故（如考试、请假等）暂停训练活动</summary>
    [Description("暂停训练")]
    Paused = 4,

    /// <summary>已退出：被试主动申请退出研究，数据保留但不再进行新训练</summary>
    [Description("已退出")]
    Withdrawn = 5,

    /// <summary>已失访：被试失去联系超过预设阈值（如连续 14 天无登录）</summary>
    [Description("已失访")]
    Lost = 6,

    /// <summary>已完成：被试按计划完成了全部训练和测评任务</summary>
    [Description("已完成")]
    Completed = 7,

    /// <summary>已冻结：管理员或合规流程冻结该账号，暂时禁止所有操作</summary>
    [Description("已冻结")]
    Frozen = 8
}

/// <summary>
/// 被试对研究项目的知情同意签署状态。
/// 🧠 伦理合规背景：根据《赫尔辛基宣言》和《涉及人的生物医学研究伦理审查办法》，
/// 所有参与研究的被试必须在充分了解研究目的、方法、风险和收益后，
/// 自愿签署知情同意书（Informed Consent Form）。未成年人还需获得监护人授权。
/// 签署状态的管理是伦理合规审计的核心内容之一。
/// 📘 语法：枚举的每个值都应当互斥且有明确含义，避免歧义。
/// </summary>
public enum XyConsentStatusEnum
{
    /// <summary>未签署：被试尚未查看或签署知情同意书</summary>
    [Description("未签署")]
    Unsigned = 0,

    /// <summary>已签署：被试已在线签署知情同意书</summary>
    [Description("已签署")]
    Signed = 1,

    /// <summary>已撤回：被试撤回同意，要求退出研究或停止数据处理</summary>
    [Description("已撤回")]
    Withdrawn = 2,

    /// <summary>版本过期：当前签署的知情同意书版本已更新，需要被试重新签署</summary>
    [Description("版本过期")]
    Expired = 3,

    /// <summary>未成年人待家长同意：被试未满 18 周岁，需要家长/监护人补充授权</summary>
    [Description("未成年人待家长同意")]
    GuardianPending = 4,

    /// <summary>管理员确认线下授权：家长通过线下方式（纸质版）完成了授权，
    /// 管理员在系统中记录确认。用于兼容线下流程和线上系统的过渡场景。</summary>
    [Description("管理员确认线下授权")]
    OfflineGuardianConfirmed = 5
}

/// <summary>
/// 家长/监护人授权状态。
/// 🧠 伦理合规：未满 18 周岁的被试需要家长或法定监护人签署授权书。
/// 授权方式可以是线上电子签署或线下纸质签署后由管理员录入。
/// </summary>
public enum XyGuardianConsentStatusEnum
{
    /// <summary>待授权：尚未完成授权流程</summary>
    [Description("未授权")]
    Pending = 0,

    /// <summary>已授权：家长/监护人已完成授权</summary>
    [Description("已授权")]
    Approved = 1,

    /// <summary>已撤回：家长/监护人撤回授权</summary>
    [Description("已撤回")]
    Withdrawn = 2
}

/// <summary>
/// 研究项目管理状态。
/// 🧠 业务含义：一个科研项目从创建到关闭的完整生命周期管理。
/// 项目状态决定了可执行的操作（如：只有"已通过"的项目才能招募被试）。
/// </summary>
public enum XyProjectStatusEnum
{
    /// <summary>待审核：项目创建后等待 PI 或管理员审批</summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>已通过：审核通过，可以开始招募被试和执行训练</summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>已拒绝：审核不通过，项目被退回</summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>处理中：项目正在进行数据采集阶段</summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>已完成：数据采集和训练已全部结束</summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>已关闭：项目归档关闭，数据锁库保存</summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 被试心理风险等级（非诊断化）。
/// 🧠 心理学/伦理背景：本平台定位是"亚临床认知训练工具"，不是心理诊断系统。
/// "风险等级"是指"需要关注的训练数据异常程度"，而非临床诊断结论。
/// 
/// 等级定义（从低到高）：
///   Green（绿色）：正常范围，常规关注
///   Yellow（黄色）：轻度异常，建议普通关怀
///   Orange（橙色）：中度异常，建议教师评估
///   Red（红色）：高度异常，触发预警和转介流程
/// 
/// ⚠ 非诊断化红线：这些等级绝对不能以"焦虑等级""抑郁程度"等临床术语
/// 向学生端展示。仅在教师端/科研端以中性术语（如"关注等级"）呈现。
/// 📘 语法：枚举值从 0 开始递增，便于与数据库存储和前端下拉选项对齐。
/// </summary>
public enum XyRiskLevelEnum
{
    /// <summary>绿色：正常范围，保持规律训练即可</summary>
    [Description("绿色")]
    Green = 0,

    /// <summary>黄色：建议普通关怀，提醒完成训练</summary>
    [Description("黄色")]
    Yellow = 1,

    /// <summary>橙色：建议教师查看，安排进一步评估</summary>
    [Description("橙色")]
    Orange = 2,

    /// <summary>红色：建议启动学校既有危机流程，快速响应</summary>
    [Description("红色")]
    Red = 3
}

/// <summary>
/// 心忆轻训训练/干预任务类型。
/// 🧠 心理学背景：每种任务类型对应一种认知心理学实验范式，
/// 训练不同的认知功能：
/// - NBack（1）：工作记忆刷新（Updating）能力
/// - EmotionalStroop（2）：情绪干扰抑制（Interference Control）能力
/// - SpatialSpan（3）：视空间工作记忆（Visuospatial Sketchpad）容量
/// - DigitBackward（4）：语音环路（Phonological Loop）容量
/// - EmotionLog（5）：情绪自我监测（EMA 生态瞬时评估）
/// - ControlReading（6）：RCT 主动对照活动（阅读心理学科普）
/// - DotProbe（7）：注意偏向修正（Attention Bias Modification）
/// 📘 语法：枚举值从 1 开始（而非 0），0 可用于"未指定"的默认状态。
/// </summary>
public enum XyTaskTypeEnum
{
    /// <summary>N-back 工作记忆刷新任务：判断当前刺激与 N 个前是否相同</summary>
    [Description("N-back")]
    NBack = 1,

    /// <summary>情绪 Stroop：情绪词颜色命名，测量情绪干扰抑制</summary>
    [Description("情绪Stroop")]
    EmotionalStroop = 2,

    /// <summary>空间跨度：记忆方块空间顺序，训练视空间模板</summary>
    [Description("空间导航")]
    SpatialSpan = 3,

    /// <summary>数字倒背：记忆数字序列后倒序复述，训练语音环路</summary>
    [Description("数字倒背")]
    DigitBackward = 4,

    /// <summary>情绪日志：每日压力自评 + 情绪词选择（EMA 生态瞬时评估）</summary>
    [Description("情绪日志")]
    EmotionLog = 5,

    /// <summary>主动对照阅读：RCT 对照组活动，阅读心理学科普文章</summary>
    [Description("主动对照阅读")]
    ControlReading = 6,

    /// <summary>ABM 点探测：注意偏向修正，训练注意脱离威胁刺激</summary>
    [Description("ABM点探测")]
    DotProbe = 7
}

/// <summary>
/// 量表测评时间节点。
/// 🧠 研究设计背景：RCT 方案要求多个时间点采集量表数据，
/// 以追踪干预效果的变化轨迹。
/// 
/// T0（基线）→ T0_5（第 1 周末 CEQ）→ Weekly（每周）→ T1（中测）
/// → T2（后测）→ T3（随访）+ Feedback（体验反馈）
/// 
/// 这些时点对应 BLUE.MD 第 7 节 RCT 方案中的测评矩阵。
/// </summary>
public enum XyScaleTimePointEnum
{
    /// <summary>T0 基线测评：干预开始前的初始状态测量</summary>
    [Description("基线T0")]
    T0 = 0,

    /// <summary>每周小测：干预期间的每周状态跟踪（周一自动推送）</summary>
    [Description("每周")]
    Weekly = 1,

    /// <summary>T1 中测：干预中期（通常第 6 周末）的中期评估</summary>
    [Description("中测T1")]
    T1 = 2,

    /// <summary>T2 后测：干预结束时的立即后测</summary>
    [Description("后测T2")]
    T2 = 3,

    /// <summary>T3 随访：干预结束后的追踪测量（通常间隔 1~3 个月）</summary>
    [Description("随访T3")]
    T3 = 4,

    /// <summary>训练体验反馈：被试对训练体验的主观评价（UX 评估）</summary>
    [Description("训练体验反馈")]
    Feedback = 5,

    /// <summary>T0.5 CEQ：干预第 1 周末的期望可信度量表，用于评估被试对干预的
    /// 期望等效性（Credibility/Expectancy），控制安慰剂效应</summary>
    [Description("干预第一周末(CEQ)")]
    T0_5 = 6
}

/// <summary>
/// 训练 Session 完成状态枚举。
/// 🧠 业务含义：一条训练 Session 的生命周期从"已开始"到"已完成"或"已中断"，
/// 用于追踪训练完成率这一 RCT 核心依从性指标。
/// 📘 语法：枚举值使用 [Description] 特性标注中文名称，便于前端下拉直接绑定。
/// </summary>
public enum XyTrainingCompletionStatusEnum
{
    /// <summary>已开始：Session 已创建并下发参数，被试已进入训练但未提交数据</summary>
    [Description("已开始")]
    Started = 0,

    /// <summary>已上传：前端已完成训练，Trial 数据已上报到后端</summary>
    [Description("已上传")]
    Uploaded = 1,

    /// <summary>已完成：后端已完成 Session 完整性校验和积分结算</summary>
    [Description("已完成")]
    Finished = 2,

    /// <summary>已中断：Session 在"已开始"状态超时未完成，被系统标记为孤儿中断</summary>
    [Description("已中断")]
    Interrupted = 3
}

/// <summary>
/// 随机对照试验（RCT）分组类型。
/// 🧠 实验设计背景：RCT 是被试间设计，将被试随机分配到不同组别，
/// 比较干预效果。本平台采用三组设计：
/// - Training（实验组）：接受工作记忆微训练
/// - ActiveControl（主动对照组）：接受中性活动（如科普阅读），控制注意和期望效应
/// - Waitlist（等待名单）：作为空白对照，在实验结束后可接受训练（伦理要求）
/// 📘 语法：枚举值从 1 开始，0 留给"未分组"的初始状态。
/// </summary>
public enum XyRctGroupTypeEnum
{
    /// <summary>训练组（实验组）：接受完整的工作记忆微训练干预</summary>
    [Description("训练组")]
    Training = 1,

    /// <summary>主动对照组：接受中性科普阅读，控制注意和期望效应</summary>
    [Description("主动对照组")]
    ActiveControl = 2,

    /// <summary>等待名单组：暂时不接受干预，实验结束后可进行训练（伦理合规）</summary>
    [Description("等待名单")]
    Waitlist = 3
}

/// <summary>
/// 随机化分组处理状态。
/// 🧠 业务含义：记录随机化流程的当前阶段，确保科研规程的可追溯性。
/// 锁定后不允许修改分组，防止篡改随机化结果。
/// </summary>
public enum XyRandomizationStatusEnum
{
    /// <summary>待分组：被试已入组但尚未执行随机化分配</summary>
    [Description("待分组")]
    Pending = 0,

    /// <summary>已分组：已完成随机化分配，被试有确定的组别归属</summary>
    [Description("已分组")]
    Randomized = 1,

    /// <summary>已锁定：随机化结果已锁定，不可更改</summary>
    [Description("已锁定")]
    Locked = 2
}

/// <summary>
/// 个人数据请求类型（GDPR/个人信息保护法合规）。
/// 🧠 法律合规背景：根据《个人信息保护法》和科研伦理要求，
/// 被试有权请求导出、删除自己的个人数据，或退出研究。
/// 这些请求需要经过合规审批流程处理。
/// </summary>
public enum XyDataRequestTypeEnum
{
    /// <summary>导出个人数据：被试请求获取自己的全部研究数据副本</summary>
    [Description("导出个人数据")]
    Export = 1,

    /// <summary>删除个人数据：被试请求删除自己的研究数据（受锁库限制）</summary>
    [Description("删除个人数据")]
    Delete = 2,

    /// <summary>退出研究：被试请求退出研究项目，数据将不再被采集</summary>
    [Description("退出研究")]
    Withdraw = 3
}

/// <summary>
/// 心理风险预警处理状态。
/// 🧠 业务含义：当系统检测到风险信号（量表分数异常/情绪日志风险词/连续失访等），
/// 生成预警记录。教师/心理老师需要对这些预警进行跟进处理。
/// 处理流程：待处理 → 已处理 → 已转介（如需要外部资源）→ 已关闭
/// ⚠ 非诊断化：预警是"数据异常信号"而非"诊断结论"，
/// 处理方式遵循学校既有心理危机响应流程。
/// </summary>
public enum XyRiskAlertStatusEnum
{
    /// <summary>待处理：预警记录已生成，等待教师或心理老师查看</summary>
    [Description("待处理")]
    Pending = 0,

    /// <summary>已处理：教师或心理老师已对预警进行初步处理</summary>
    [Description("已处理")]
    Handled = 1,

    /// <summary>已转介：根据评估结果将被试转介到外部专业资源</summary>
    [Description("已转介")]
    Referred = 2,

    /// <summary>已关闭：预警流程结束，记录归档</summary>
    [Description("已关闭")]
    Closed = 3
}

/// <summary>
/// 被试数据服务请求处理状态。
/// 🧠 法律合规背景：根据《个人信息保护法》和科研伦理要求，
/// 被试的数据请求（导出/删除/退出）需要经过合规审批流程。
/// 状态流转：待审核 → 已通过/已拒绝 → 处理中 → 已完成 → 已关闭
/// </summary>
public enum XyDataRequestStatusEnum
{
    /// <summary>待审核：请求已提交，等待合规专员审核</summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>已通过：合规审核通过，开始处理请求</summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>已拒绝：合规审核不通过，请求被驳回</summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>处理中：请求正在执行（如数据正在打包导出）</summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>已完成：请求已执行完成（数据已导出/删除/退出）</summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>已关闭：请求处理流程结束，记录归档</summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 数据导出任务运行状态。
/// 🧠 业务含义：当需要导出大量科研数据（如全项目 Trial 级数据）时，
/// 系统创建异步导出任务。任务经过审批后执行，执行完成后通知申请人下载。
/// 下载链接有过期时间（通常 72 小时）和审计日志。
/// </summary>
public enum XyExportJobStatusEnum
{
    /// <summary>待审核：导出申请已提交，等待审批</summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>已通过：审批通过，导出任务可以执行</summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>已拒绝：审批拒绝，无法导出</summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>处理中：导出任务正在执行（大数据量可能需要数分钟）</summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>已完成：导出文件已生成，可供下载</summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>已关闭：导出任务归档（下载链接已过期或文件已删除）</summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 科研数据锁库状态。
/// 🧠 科研合规：在大数据分析和论文发表前，需要将研究数据进行锁库（Lock），
/// 防止事后修改保证数据完整性。锁库后原始数据不可修改，解锁需审批并记录原因。
/// 状态流转：Unlocked（未锁定）→ Locked（已锁定）→ Released（已解锁/审核后）
/// 
/// 锁库是科研诚信（Research Integrity）的关键一环，
/// 符合国际期刊对数据完整性的审查要求。
/// </summary>
public enum XyDataLockStatusEnum
{
    /// <summary>未锁定：数据可正常写入和修改</summary>
    [Description("未锁定")]
    Unlocked = 0,

    /// <summary>已锁定：数据处于只读保护状态，不可修改原始记录</summary>
    [Description("已锁定")]
    Locked = 1,

    /// <summary>已解锁：经审批流程后暂时解锁，允许有限的数据修正</summary>
    [Description("已解锁")]
    Released = 2
}

/// <summary>
/// 审计日志事件分类。
/// 🧠 合规审计背景：系统所有重要操作（账号创建/数据修改/权限变更/风险处理等）
/// 都需要记录审计日志。本枚举划分事件类别，便于审计员按类别检索过滤。
/// 审计日志的完整性和不可篡改性由后端数据库事务保障。
/// 📘 语法：枚举值用 2 的幂（1,2,4,8...）标记，支持按位标记（Flags），
/// 不过此处仅是分类标记，不需要 FlagsAttribute。
/// </summary>
public enum XyAuditEventTypeEnum
{
    /// <summary>账号操作：创建、禁用、解锁、重置密码等</summary>
    [Description("账号")]
    Account = 1,

    /// <summary>训练相关：Session 创建/上传/完整性校验</summary>
    [Description("训练")]
    Training = 2,

    /// <summary>测评相关：量表提交、结果计算、异常分数标记</summary>
    [Description("测评")]
    Scale = 3,

    /// <summary>风险相关：预警触发、风险升级、转介记录</summary>
    [Description("风险")]
    Risk = 4,

    /// <summary>数据操作：锁库/解锁、导出/下载、数据删除</summary>
    [Description("数据")]
    Data = 5
}

/// <summary>
/// 通用合规/流程审核状态。
/// 🧠 业务含义：多个业务流程（数据请求、导出审批、内容审核等）共享同一个
/// 审核状态流转模型。提取为通用枚举避免重复定义。
/// 状态流转：Pending（待审核）→ Approved（通过）或 Rejected（拒绝）
/// → Processing（处理中）→ Completed（完成）→ Closed（关闭归档）
/// </summary>
public enum XyReviewStatusEnum
{
    /// <summary>待审核：提交但尚未经过人工审核</summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>已通过：审核通过，可以进入下一阶段</summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>已拒绝：审核不通过，附带拒绝原因</summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>处理中：审核通过后正在执行中</summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>已完成：流程已执行完成</summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>已关闭：流程归档结束</summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 训练 Session（单次训练单元）生命周期状态。
/// 🧠 业务含义：一次完整的训练单元从前端创建（Started）→ 数据上传（Uploaded）
/// → 后端结算完成（Finished），或超时中断（Interrupted）。
/// 每次 Start Session API 调用生成一个新的 Session 记录，
/// Finish Session API 在 Trial 数据全部上传后完成结算。
/// 
/// 孤儿 Session 检测：Started 状态超过 2 小时仍无 Upload 的 Session，
/// 由后台定时任务（XySessionOrphanWorker）自动标记为 Interrupted。
/// </summary>
public enum XySessionStatusEnum
{
    /// <summary>已开始：Session 已创建，前端进行中</summary>
    [Description("已开始")]
    Started = 0,

    /// <summary>已上传：前端 Trial 数据已成功上报到后端</summary>
    [Description("已上传")]
    Uploaded = 1,

    /// <summary>已完成：后端已完成 Session 完整性和积分结算</summary>
    [Description("已完成")]
    Finished = 2,

    /// <summary>已中断：Session 超时未完成，被系统标记为中断</summary>
    [Description("已中断")]
    Interrupted = 3
}

/// <summary>
/// 导出文件下载审计终态。
/// 🧠 业务含义（审阅报告 P0-2：下载审计语义）：
/// "验签解密通过"只代表下载"开始"，不代表文件完整到达调用方。
/// Started（验签通过、流开始下发）→ Completed（流读到 EOF 后正常关闭）
/// 或 Aborted（客户端断连/取消/传输中断，未读到 EOF 即关闭）。
/// 终态由服务端下载追踪流在流关闭时回写，客户端无法伪造。
/// </summary>
public enum XyExportDownloadStatusEnum
{
    /// <summary>已开始：验签解密通过，下载流已建立，等待传输终结</summary>
    [Description("已开始")]
    Started = 0,

    /// <summary>已完成：下载流读到 EOF 并正常关闭，文件完整下发</summary>
    [Description("已完成")]
    Completed = 1,

    /// <summary>已中止：未读到 EOF 流即关闭（客户端断连/取消/传输中断）</summary>
    [Description("已中止")]
    Aborted = 2
}
