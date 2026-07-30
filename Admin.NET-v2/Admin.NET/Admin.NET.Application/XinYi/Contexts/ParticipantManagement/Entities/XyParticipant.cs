using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 被试档案实体（XyParticipant）—— 系统的核心领域实体之一。
/// </summary>
/// <remarks>
/// 👤 业务含义：
/// 每个被试（Participant）对应一个实际的学生用户，是心忆轻训系统中的核心参与者。
/// 一条 XyParticipant 记录关联一个系统用户账号（SysUser），
/// 承载该学生在项目中的生命周期状态、RCT 分组信息、知情同意签署状态
/// 以及心理风险等级等关键属性。
/// 
/// 🧪 状态管理：
/// 被试有完整的生命周期状态机（XyParticipantStatusEnum）：
/// PendingLogin（待首次登录）→ PendingConsent（待签署知情同意）→ 
/// PendingBaseline（待基线测评）→ Training（训练中）→ ...
/// 状态迁移由 XyParticipantStateMachine 纯函数控制。
/// 
/// 🏫 关联关系：
/// - UserId → SysUser（系统登录账号）
/// - ClassId → XyClass（所在班级）
/// - ProjectId → XyProject（所属研究项目）
/// - RctGroupId → XyRctGroup（RCT 随机分组）
/// 
/// 📘 唯一索引：
/// UserId 唯一索引：一个系统用户只能对应一个被试档案。
/// (ProjectId, ParticipantNo) 联合唯一索引：项目内被试编号唯一。
/// </remarks>
[SugarTable("xy_participant", "心忆轻训被试档案表")]
[SugarIndex("idx_xy_participant_user", nameof(UserId), OrderByType.Asc, true)]
[SugarIndex("idx_xy_participant_project_no", nameof(ProjectId), OrderByType.Asc, nameof(ParticipantNo), OrderByType.Asc, true)]
[SugarIndex("idx_xy_participant_class", nameof(ClassId), OrderByType.Asc)]
public class XyParticipant : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 系统用户表（SysUser）的关联 Id，用于登录认证和权限系统。
    /// 一个 SysUser 最多对应一个 XyParticipant（UserId 唯一索引保证）。
    /// </summary>
    [SugarColumn(ColumnDescription = "系统用户Id")]
    public long UserId { get; set; }

    /// <summary>
    /// 被试编号，项目内唯一（由 ProjectId + ParticipantNo 联合唯一索引保证）。
    /// 采用脱敏或自动生成的方式，格式如 "RCT2026-0001"。
    /// 用于科研数据的去标识化处理，替代真实姓名在数据分析中使用。
    /// </summary>
    /// <remarks>
    /// 🔒 数据去标识化：
    /// 根据《个人信息保护法》和科研伦理要求，数据分析中应使用被试编号
    /// 而非真实姓名或学号，以保护学生隐私。
    /// </remarks>
    [SugarColumn(ColumnDescription = "被试编号", Length = 64)]
    [Required, MaxLength(64)]
    public string ParticipantNo { get; set; }

    /// <summary>
    /// 所属的科研干预项目 Id，外键逻辑关联 xy_project 表。
    /// 一个被试只能属于一个项目，跨项目需要不同的被试档案。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 关联的学校 Id，冗余存储以加速按学校维度查询。
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 关联的班级 Id，外键逻辑关联 xy_class 表。
    /// 班级变更时更新，历史数据保留在训练会话的时间快照中。
    /// </summary>
    [SugarColumn(ColumnDescription = "班级Id")]
    public long ClassId { get; set; }

    /// <summary>
    /// 年级名称，静态保留被试入组时的年级信息。
    /// 即使后来年级名称发生变化，此字段仍保留历史值，用于纵向分析。
    /// </summary>
    [SugarColumn(ColumnDescription = "年级", Length = 32)]
    [MaxLength(32)]
    public string GradeName { get; set; }

    /// <summary>
    /// 性别：男/女/其他。
    /// 用于 RCT 分层随机化的协变量，以及后续的亚组分析。
    /// </summary>
    [SugarColumn(ColumnDescription = "性别", Length = 16)]
    [MaxLength(16)]
    public string Gender { get; set; }

    /// <summary>
    /// 年龄段标签，例如 "12-14岁"、"15-17岁"。
    /// 用于按年龄段分组分析和分层随机。
    /// </summary>
    [SugarColumn(ColumnDescription = "年龄段", Length = 32)]
    [MaxLength(32)]
    public string AgeRange { get; set; }

    /// <summary>
    /// 是否为未成年人（未满 18 周岁）。
    /// 若为未成年人，系统强制要求完成家长知情授权书的签署，
    /// 否则不允许进入训练阶段。
    /// </summary>
    /// <remarks>
    /// ⚖️ 法律合规：
    /// 根据《未成年人保护法》和《涉及人的生物医学研究伦理审查办法》，
    /// 未成年人参与研究必须获得其监护人的知情同意。
    /// 默认值为 true（即默认按未成年人处理），确保安全。
    /// </remarks>
    [SugarColumn(ColumnDescription = "是否未成年人")]
    public bool IsMinor { get; set; } = true;

    /// <summary>
    /// 被试个人对知情同意书的签署状态。
    /// 状态包括：Unsigned（未签署）、Signed（已签署）、Withdrawn（已撤回）等。
    /// 由 ConsentStatus 枚举管理。
    /// </summary>
    [SugarColumn(ColumnDescription = "知情同意状态")]
    public XyConsentStatusEnum ConsentStatus { get; set; } = XyConsentStatusEnum.Unsigned;

    /// <summary>
    /// 监护人（家长）授权状态。
    /// 对于未成年人，如果 GuardianConsentStatus 为 GuardianPending
    /// （待收集家长授权），系统将锁定该学生进入训练。
    /// </summary>
    [SugarColumn(ColumnDescription = "监护人授权状态")]
    public XyConsentStatusEnum GuardianConsentStatus { get; set; } = XyConsentStatusEnum.GuardianPending;

    /// <summary>
    /// 被试当前分配到的 RCT 随机分组 Id。
    /// 关联到 XyRctGroup 表，确定该被试属于干预组还是对照组。
    /// 未完成随机化前为 null。
    /// </summary>
    [SugarColumn(ColumnDescription = "RCT组Id")]
    public long? RctGroupId { get; set; }

    /// <summary>
    /// 被试当前的心理危机风险等级。
    /// 等级包括：Green（正常）、Blue（低关注）、Orange（中关注）、Red（高危）。
    /// 由风险规则引擎根据量表评估结果和训练表现自动判定，
    /// 也可在科研端由心理教师手动调整。
    /// 默认值为 Green（安全）。
    /// </summary>
    /// <remarks>
    /// 🚦 分级管控策略：
    /// - Green：正常状态，常规训练
    /// - Blue：轻微波动，建议关注，可继续训练
    /// - Orange：存在一定风险，需心理教师介入评估
    /// - Red：高危状态，系统触发预警通知，需立即转介
    /// </remarks>
    [SugarColumn(ColumnDescription = "风险等级")]
    public XyRiskLevelEnum RiskLevel { get; set; } = XyRiskLevelEnum.Green;

    /// <summary>
    /// 被试生命周期状态。
    /// 包含 PendingLogin（待首次登录）、PendingConsent（待知情同意）、
    /// PendingBaseline（待基线测评）、Training（训练中）、
    /// Paused（暂停）、Frozen（冻结）、Completed（完成）、Dropped（脱落）等。
    /// 状态迁移由 XyParticipantStateMachine 纯函数控制，详见 Domain/。
    /// </summary>
    [SugarColumn(ColumnDescription = "被试状态")]
    public XyParticipantStatusEnum Status { get; set; } = XyParticipantStatusEnum.PendingLogin;
}
