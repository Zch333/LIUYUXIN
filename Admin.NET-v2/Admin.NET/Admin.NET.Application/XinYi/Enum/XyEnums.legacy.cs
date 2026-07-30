#if false
using System.ComponentModel;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训学生账号状态。
/// </summary>
public enum XyAccountStatusEnum
{
    /// <summary>
    /// 账号已创建，但尚未完成首次登录
    /// </summary>
    [Description("待首次登录")]
    PendingLogin = 0,

    /// <summary>
    /// 账号状态正常，可正常登录和进行训练/测评
    /// </summary>
    [Description("正常")]
    Enabled = 1,

    /// <summary>
    /// 账号已被管理员或系统禁用，无法登录
    /// </summary>
    [Description("禁用")]
    Disabled = 2,

    /// <summary>
    /// 账号由于异常操作或多次密码错误被临时锁定
    /// </summary>
    [Description("锁定")]
    Locked = 3
}

/// <summary>
/// 心忆轻训被试生命周期状态。
/// </summary>
public enum XyParticipantStatusEnum
{
    /// <summary>
    /// 账号已开通，等待被试进行首次登录激活
    /// </summary>
    [Description("待首次登录")]
    PendingLogin = 0,

    /// <summary>
    /// 已登录，等待被试或其监护人签署/确认知情同意书
    /// </summary>
    [Description("待知情同意")]
    PendingConsent = 1,

    /// <summary>
    /// 已签署知情同意书，等待完成基线测评（T0测验）
    /// </summary>
    [Description("待基线测评")]
    PendingBaseline = 2,

    /// <summary>
    /// 已完成基线测评，正在进行日常干预训练或对照任务
    /// </summary>
    [Description("训练中")]
    Training = 3,

    /// <summary>
    /// 训练因故暂停（如假期、请假等）
    /// </summary>
    [Description("暂停训练")]
    Paused = 4,

    /// <summary>
    /// 被试或监护人主动申请退出研究项目，终止数据采集
    /// </summary>
    [Description("已退出")]
    Withdrawn = 5,

    /// <summary>
    /// 随访期或训练期内失去联系，无法获取后续数据
    /// </summary>
    [Description("已失访")]
    Lost = 6,

    /// <summary>
    /// 已按项目要求完成所有训练、中测、后测及随访任务
    /// </summary>
    [Description("已完成")]
    Completed = 7,

    /// <summary>
    /// 被试账号已被冻结（如管理员或合规人员介入禁用）
    /// </summary>
    [Description("已冻结")]
    Frozen = 8
}

/// <summary>
/// 心忆轻训知情同意签署状态。
/// </summary>
public enum XyConsentStatusEnum
{
    /// <summary>
    /// 尚未阅读并签署知情同意书
    /// </summary>
    [Description("未签署")]
    Unsigned = 0,

    /// <summary>
    /// 被试或监护人已正式在线签署知情同意书
    /// </summary>
    [Description("已签署")]
    Signed = 1,

    /// <summary>
    /// 被试或监护人撤回了已签署的知情同意，数据需依合规处理
    /// </summary>
    [Description("已撤回")]
    Withdrawn = 2,

    /// <summary>
    /// 签署的知情同意书版本已过期，需重新签署新版本
    /// </summary>
    [Description("版本过期")]
    Expired = 3,

    /// <summary>
    /// 未成年人被试已登录，但仍需等待家长/监护人进行授权确认
    /// </summary>
    [Description("未成年人待家长同意")]
    GuardianPending = 4,

    /// <summary>
    /// 管理员已线下核对并确认了家长的纸质或线下授权书
    /// </summary>
    [Description("管理员确认线下授权")]
    OfflineGuardianConfirmed = 5
}

/// <summary>
/// 心忆轻训家长/监护人授权状态。
/// </summary>
public enum XyGuardianConsentStatusEnum
{
    /// <summary>
    /// 家长尚未进行授权操作，等待签署
    /// </summary>
    [Description("未授权")]
    Pending = 0,

    /// <summary>
    /// 家长已成功提交授权同意书
    /// </summary>
    [Description("已授权")]
    Approved = 1,

    /// <summary>
    /// 家长撤回了对未成年人参与项目的授权
    /// </summary>
    [Description("已撤回")]
    Withdrawn = 2
}

/// <summary>
/// 心忆轻训研究项目状态。
/// </summary>
public enum XyProjectStatusEnum
{
    /// <summary>
    /// 项目已创建，等待合规或上级管理员审核
    /// </summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>
    /// 项目已通过审核，允许正式开展
    /// </summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>
    /// 项目审核未通过，处于拒绝状态
    /// </summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>
    /// 项目正在进行中，被试正积极录入或训练
    /// </summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>
    /// 项目已顺利完成，所有阶段性数据收集已结束
    /// </summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>
    /// 项目已由管理员提前手动关闭
    /// </summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 心忆轻训被试心理风险等级。
/// </summary>
public enum XyRiskLevelEnum
{
    /// <summary>
    /// 低风险或无明显风险，正常状态
    /// </summary>
    [Description("绿色")]
    Green = 0,

    /// <summary>
    /// 轻度风险，建议老师或系统持续关注，可能触发自动微干预
    /// </summary>
    [Description("黄色")]
    Yellow = 1,

    /// <summary>
    /// 中度风险，建议限制高负荷训练，视情况联系学校心理中心
    /// </summary>
    [Description("橙色")]
    Orange = 2,

    /// <summary>
    /// 高风险，系统需立刻发出红色预警，限制训练并建议紧急心理干预或转介
    /// </summary>
    [Description("红色")]
    Red = 3
}

/// <summary>
/// 心忆轻训训练或干预任务类型。
/// </summary>
public enum XyTaskTypeEnum
{
    /// <summary>
    /// 工作记忆训练：N-Back 任务
    /// </summary>
    [Description("N-back")]
    NBack = 1,

    /// <summary>
    /// 认知抑制训练：情绪 Stroop 任务
    /// </summary>
    [Description("情绪Stroop")]
    EmotionalStroop = 2,

    /// <summary>
    /// 空间记忆工作宽带：空间导航/空间广度任务
    /// </summary>
    [Description("空间导航")]
    SpatialSpan = 3,

    /// <summary>
    /// 听觉工作记忆：数字倒背任务
    /// </summary>
    [Description("数字倒背")]
    DigitBackward = 4,

    /// <summary>
    /// 情绪自我监控：情绪日志记录
    /// </summary>
    [Description("情绪日志")]
    EmotionLog = 5,

    /// <summary>
    /// 主动对照组任务：对照阅读及理解任务
    /// </summary>
    [Description("主动对照阅读")]
    ControlReading = 6
}

/// <summary>
/// 心忆轻训量表测评时间节点。
/// </summary>
public enum XyScaleTimePointEnum
{
    /// <summary>
    /// T0基线测验，在干预训练正式开始前进行
    /// </summary>
    [Description("基线T0")]
    T0 = 0,

    /// <summary>
    /// 每周定期进行的简易跟踪性量表或情绪评估
    /// </summary>
    [Description("每周")]
    Weekly = 1,

    /// <summary>
    /// T1中测，一般在干预中期（例如第4周）进行
    /// </summary>
    [Description("中测T1")]
    T1 = 2,

    /// <summary>
    /// T2后测，在规定干预周期结束（例如第8周）时进行
    /// </summary>
    [Description("后测T2")]
    T2 = 3,

    /// <summary>
    /// T3随访评估，在干预结束一段时间后（如1个月、3个月后）进行
    /// </summary>
    [Description("随访T3")]
    T3 = 4,

    /// <summary>
    /// 针对训练过程、系统易用性等的主观体验反馈问卷
    /// </summary>
    [Description("训练体验反馈")]
    Feedback = 5
}

/// <summary>
/// 心忆轻训训练计划完成状态。
/// </summary>
public enum XyTrainingCompletionStatusEnum
{
    /// <summary>
    /// 被试已进入训练，Session 正在运行中
    /// </summary>
    [Description("已开始")]
    Started = 0,

    /// <summary>
    /// 训练数据已上传至服务器，但尚待结算或最终验证
    /// </summary>
    [Description("已上传")]
    Uploaded = 1,

    /// <summary>
    /// 训练已正常结束，且相关积分或状态更新已结算完成
    /// </summary>
    [Description("已完成")]
    Finished = 2,

    /// <summary>
    /// 训练由于网络异常、被试手动关闭或其他原因被中断
    /// </summary>
    [Description("已中断")]
    Interrupted = 3
}

/// <summary>
/// 随机对照试验（RCT）分组类型。
/// </summary>
public enum XyRctGroupTypeEnum
{
    /// <summary>
    /// 干预组/实验组：接受目标轻训记忆或认知训练任务
    /// </summary>
    [Description("训练组")]
    Training = 1,

    /// <summary>
    /// 主动对照组：接受难度低且不具备干预强度的对照任务（如轻阅读）
    /// </summary>
    [Description("主动对照组")]
    ActiveControl = 2,

    /// <summary>
    /// 等待名单对照组：干预期间不接受任何任务，随访结束后再提供训练
    /// </summary>
    [Description("等待名单")]
    Waitlist = 3
}

/// <summary>
/// 随机化分组处理状态。
/// </summary>
public enum XyRandomizationStatusEnum
{
    /// <summary>
    /// 被试已创建，等待随机分配分组
    /// </summary>
    [Description("待分组")]
    Pending = 0,

    /// <summary>
    /// 已通过算法随机分配到指定RCT组别，但群组分配仍可调整
    /// </summary>
    [Description("已分组")]
    Randomized = 1,

    /// <summary>
    /// 随机分组已锁定，不可随意修改，进入正式流程
    /// </summary>
    [Description("已锁定")]
    Locked = 2
}

/// <summary>
/// 个人数据请求与隐私处理类型。
/// </summary>
public enum XyDataRequestTypeEnum
{
    /// <summary>
    /// 导出个人所有测评与训练相关明细数据（符合知情权）
    /// </summary>
    [Description("导出个人数据")]
    Export = 1,

    /// <summary>
    /// 请求删除个人数据，或对敏感数据进行去标识化处理（符合被遗忘权）
    /// </summary>
    [Description("删除个人数据")]
    Delete = 2,

    /// <summary>
    /// 申请中途退出本项研究，同时可要求销毁或归档已收集数据
    /// </summary>
    [Description("退出研究")]
    Withdraw = 3
}

/// <summary>
/// 被试心理风险预警处理状态。
/// </summary>
public enum XyRiskAlertStatusEnum
{
    /// <summary>
    /// 预警刚触发，等待研究人员、心理老师或运营团队核实与评估
    /// </summary>
    [Description("待处理")]
    Pending = 0,

    /// <summary>
    /// 已通过电访、面谈或提供轻干预完成日常处理
    /// </summary>
    [Description("已处理")]
    Handled = 1,

    /// <summary>
    /// 风险较高，已启动正式转介流程，转介至专业心理咨询机构或医院
    /// </summary>
    [Description("已转介")]
    Referred = 2,

    /// <summary>
    /// 预警已被评估为误报或跟踪处理完毕，作归档关闭
    /// </summary>
    [Description("已关闭")]
    Closed = 3
}

/// <summary>
/// 被试数据服务请求状态。
/// </summary>
public enum XyDataRequestStatusEnum
{
    /// <summary>
    /// 请求已提交，等待合规管理员或系统审核
    /// </summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>
    /// 审核已通过，允许执行对应的数据操作
    /// </summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>
    /// 审核未通过，请求被拒绝
    /// </summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>
    /// 请求已被接受，后台系统正在处理数据中（如生成导出包）
    /// </summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>
    /// 数据操作（如导出下载包生成、敏感数据抹除）已最终完成
    /// </summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>
    /// 用户撤销请求或由管理员关闭
    /// </summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 大数据导出任务运行状态。
/// </summary>
public enum XyExportJobStatusEnum
{
    /// <summary>
    /// 导出任务正等待合规管理员或系统审核
    /// </summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>
    /// 审核通过，等待任务调度器分配工作线程执行
    /// </summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>
    /// 导出任务被审核人拒绝执行
    /// </summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>
    /// 导出程序正在读取数据库、生成Excel或打包Zip文件中
    /// </summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>
    /// 导出文件已成功生成并安全保存，处于可下载状态
    /// </summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>
    /// 导出任务超时、取消或由系统关闭
    /// </summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 数据锁定状态。
/// </summary>
public enum XyDataLockStatusEnum
{
    /// <summary>
    /// 数据处于开放录入或修改状态，未被锁定
    /// </summary>
    [Description("未锁定")]
    Unlocked = 0,

    /// <summary>
    /// 数据已执行正式锁定，非特殊权限人员无法修改任何记录
    /// </summary>
    [Description("已锁定")]
    Locked = 1,

    /// <summary>
    /// 数据锁曾被临时释放，允许纠错，包含了解锁流转日志
    /// </summary>
    [Description("已解锁")]
    Released = 2
}

/// <summary>
/// 审计日志分类。
/// </summary>
public enum XyAuditEventTypeEnum
{
    /// <summary>
    /// 用户账号生命周期相关事件（创建、重置密码、禁用等）
    /// </summary>
    [Description("账号")]
    Account = 1,

    /// <summary>
    /// 干预/对照训练过程相关事件（开始、上传、中断等）
    /// </summary>
    [Description("训练")]
    Training = 2,

    /// <summary>
    /// 量表测评答题与分数触发事件（提交、查看解析等）
    /// </summary>
    [Description("测评")]
    Scale = 3,

    /// <summary>
    /// 心理预警风险识别与跟踪干预事件（触发黄色预警、转介建议等）
    /// </summary>
    [Description("风险")]
    Risk = 4,

    /// <summary>
    /// 核心数据库锁定、导出、敏感擦除等合规相关事件
    /// </summary>
    [Description("数据")]
    Data = 5
}

/// <summary>
/// 通用合规/流程审核状态。
/// </summary>
public enum XyReviewStatusEnum
{
    /// <summary>
    /// 流程正处于待审核阶段
    /// </summary>
    [Description("待审核")]
    Pending = 0,

    /// <summary>
    /// 审核通过，同意执行
    /// </summary>
    [Description("已通过")]
    Approved = 1,

    /// <summary>
    /// 审核被驳回/拒绝
    /// </summary>
    [Description("已拒绝")]
    Rejected = 2,

    /// <summary>
    /// 业务流程处理中
    /// </summary>
    [Description("处理中")]
    Processing = 3,

    /// <summary>
    /// 审核流程最终归档完成
    /// </summary>
    [Description("已完成")]
    Completed = 4,

    /// <summary>
    /// 审核流程被中途关闭
    /// </summary>
    [Description("已关闭")]
    Closed = 5
}

/// <summary>
/// 训练Session（单元）生命周期状态。
/// </summary>
public enum XySessionStatusEnum
{
    /// <summary>
    /// 训练Session已被前端开启，正处于交互过程中
    /// </summary>
    [Description("已开始")]
    Started = 0,

    /// <summary>
    /// 包含单次答题(Trials)的明细数据已成功同步上传至服务器，等待完整性归档
    /// </summary>
    [Description("已上传")]
    Uploaded = 1,

    /// <summary>
    /// 训练Session已成功结算并归档，被试获得相应积分
    /// </summary>
    [Description("已完成")]
    Finished = 2,

    /// <summary>
    /// 训练被被试手动或异常退出，被记录为中断状态
    /// </summary>
    [Description("已中断")]
    Interrupted = 3
}
#endif
