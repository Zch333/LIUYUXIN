#if false
using Admin.NET.Core;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训学校信息实体。
/// 用于管理参与轻训研究和干预项目的学校基本信息。
/// </summary>
[SugarTable("xy_school", "心忆轻训学校表")]
[SugarIndex("idx_xy_school_code", nameof(Code), OrderByType.Asc, true)]
public class XySchool : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 学校名称，例如“心忆第一中学”
    /// </summary>
    [SugarColumn(ColumnDescription = "学校名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 唯一学校编码，用于批量导入和接口标识，具有唯一索引
    /// </summary>
    [SugarColumn(ColumnDescription = "学校编码", Length = 64)]
    [Required, MaxLength(64)]
    public string Code { get; set; }

    /// <summary>
    /// 学校项目主要联系人/负责人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "学校联系人", Length = 64)]
    [MaxLength(64)]
    public string ContactName { get; set; }

    /// <summary>
    /// 联系人电话，用于紧急联络或跟进
    /// </summary>
    [SugarColumn(ColumnDescription = "联系电话", Length = 32)]
    [MaxLength(32)]
    public string ContactPhone { get; set; }

    /// <summary>
    /// 备注信息，例如项目推行背景或限制条件
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 256)]
    [MaxLength(256)]
    public string Remark { get; set; }
}

/// <summary>
/// 心忆轻训学校年级信息实体。
/// 用于将学校内的班级和被试按学届/年级进行分类管理。
/// </summary>
[SugarTable("xy_grade", "心忆轻训年级表")]
public class XyGrade : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的学校Id
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 年级名称，例如“高一”、“初一”
    /// </summary>
    [SugarColumn(ColumnDescription = "年级名称", Length = 64)]
    [Required, MaxLength(64)]
    public string Name { get; set; }

    /// <summary>
    /// 入学年份，用于动态计算学届，如 2025
    /// </summary>
    [SugarColumn(ColumnDescription = "入学年份")]
    public int EntranceYear { get; set; }
}

/// <summary>
/// 心忆轻训班级信息实体。
/// 包含心理老师和班主任的管理职责关联。
/// </summary>
[SugarTable("xy_class", "心忆轻训班级表")]
[SugarIndex("idx_xy_class_school", nameof(SchoolId), OrderByType.Asc)]
public class XyClass : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的学校Id
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 关联的年级Id（可空，部分自由班级可能不挂载特定年级）
    /// </summary>
    [SugarColumn(ColumnDescription = "年级Id")]
    public long? GradeId { get; set; }

    /// <summary>
    /// 班级名称，例如“一班”、“卓越班”
    /// </summary>
    [SugarColumn(ColumnDescription = "班级名称", Length = 64)]
    [Required, MaxLength(64)]
    public string Name { get; set; }

    /// <summary>
    /// 负责该班级的心理教师（系统用户Id），具有该班级被试的查看和危机处理权限
    /// </summary>
    [SugarColumn(ColumnDescription = "心理教师用户Id")]
    public long? TeacherUserId { get; set; }

    /// <summary>
    /// 该班级的班主任（系统用户Id），通常作为知情同意和日常督促的配合人员
    /// </summary>
    [SugarColumn(ColumnDescription = "班主任用户Id")]
    public long? AdvisorUserId { get; set; }
}

/// <summary>
/// 心忆轻训科学研究项目实体。
/// 定义干预项目的边界、RCT盲态、研究周期和测评时点设置。
/// </summary>
[SugarTable("xy_project", "心忆轻训研究项目表")]
[SugarIndex("idx_xy_project_code", nameof(ProjectCode), OrderByType.Asc, true)]
public class XyProject : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 项目名称，例如“2026年青少年工作记忆干预研究”
    /// </summary>
    [SugarColumn(ColumnDescription = "项目名称", Length = 128)]
    [Required, MaxLength(128)]
    public string ProjectName { get; set; }

    /// <summary>
    /// 项目唯一编号，用作被试自动编号的前缀，且具有唯一约束
    /// </summary>
    [SugarColumn(ColumnDescription = "项目编号", Length = 64)]
    [Required, MaxLength(64)]
    public string ProjectCode { get; set; }

    /// <summary>
    /// 首席科学家/主要研究者（PI）的用户Id
    /// </summary>
    [SugarColumn(ColumnDescription = "PI用户Id")]
    public long? PiUserId { get; set; }

    /// <summary>
    /// 关联开展的学校Id，单中心研究适用，多中心可为空
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long? SchoolId { get; set; }

    /// <summary>
    /// 研究项目计划正式启动日期
    /// </summary>
    [SugarColumn(ColumnDescription = "开始日期")]
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// 研究项目计划结束或截止数据采集的日期
    /// </summary>
    [SugarColumn(ColumnDescription = "结束日期")]
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// 目标被试样本量，用于进度达成率分析
    /// </summary>
    [SugarColumn(ColumnDescription = "样本目标")]
    public int SampleTarget { get; set; }

    /// <summary>
    /// 项目测评时点规则配置JSON，如 T0/T1/T2 各阶段的开放时间段与关联量表
    /// </summary>
    [SugarColumn(ColumnDescription = "测评时点配置JSON", ColumnDataType = "text", IsNullable = true)]
    public string TimePointConfigJson { get; set; }

    /// <summary>
    /// 项目的合规或审核状态，支持待审核、已通过、已拒绝等状态流转
    /// </summary>
    [SugarColumn(ColumnDescription = "项目状态")]
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;
}

/// <summary>
/// 心忆轻训科研项目成员关联实体。
/// 用于维护科研组内部成员对特定项目的访问与操作角色。
/// </summary>
[SugarTable("xy_project_member", "心忆轻训项目成员表")]
public class XyProjectMember : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的项目Id
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 系统用户Id（如研究助理、合规专家、数据管理员等）
    /// </summary>
    [SugarColumn(ColumnDescription = "用户Id")]
    public long UserId { get; set; }

    /// <summary>
    /// 项目内的角色编码，如 "CoPI" (共同PI), "RA" (研究助理), "Compliance" (合规员)
    /// </summary>
    [SugarColumn(ColumnDescription = "项目角色编码", Length = 64)]
    [MaxLength(64)]
    public string RoleCode { get; set; }
}

/// <summary>
/// 心忆轻训被试档案实体。
/// 包含被试生命周期状态、RCT分组标签、知情同意签署及安全风险红黄牌标记。
/// </summary>
[SugarTable("xy_participant", "心忆轻训被试档案表")]
[SugarIndex("idx_xy_participant_user", nameof(UserId), OrderByType.Asc, true)]
[SugarIndex("idx_xy_participant_project_no", nameof(ProjectId), OrderByType.Asc, nameof(ParticipantNo), OrderByType.Asc, true)]
[SugarIndex("idx_xy_participant_class", nameof(ClassId), OrderByType.Asc)]
public class XyParticipant : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 系统用户表(SysUser)的关联Id，用于登录和权限系统
    /// </summary>
    [SugarColumn(ColumnDescription = "系统用户Id")]
    public long UserId { get; set; }

    /// <summary>
    /// 脱敏或自动生成的被试唯一编号，项目内不可重复，用于科研数据去标识化
    /// </summary>
    [SugarColumn(ColumnDescription = "被试编号", Length = 64)]
    [Required, MaxLength(64)]
    public string ParticipantNo { get; set; }

    /// <summary>
    /// 所属的科研干预项目Id
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 关联的学校Id
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 关联的班级Id
    /// </summary>
    [SugarColumn(ColumnDescription = "班级Id")]
    public long ClassId { get; set; }

    /// <summary>
    /// 年级名称，静态保留当时年级信息
    /// </summary>
    [SugarColumn(ColumnDescription = "年级", Length = 32)]
    [MaxLength(32)]
    public string GradeName { get; set; }

    /// <summary>
    /// 性别：男/女/其他
    /// </summary>
    [SugarColumn(ColumnDescription = "性别", Length = 16)]
    [MaxLength(16)]
    public string Gender { get; set; }

    /// <summary>
    /// 年龄段标签，例如“12-14岁”
    /// </summary>
    [SugarColumn(ColumnDescription = "年龄段", Length = 32)]
    [MaxLength(32)]
    public string AgeRange { get; set; }

    /// <summary>
    /// 是否为未成年人，若为未成年人则强制要求签署家长知情授权书
    /// </summary>
    [SugarColumn(ColumnDescription = "是否未成年人")]
    public bool IsMinor { get; set; } = true;

    /// <summary>
    /// 被试个人对知情同意书的签署状态
    /// </summary>
    [SugarColumn(ColumnDescription = "知情同意状态")]
    public XyConsentStatusEnum ConsentStatus { get; set; } = XyConsentStatusEnum.Unsigned;

    /// <summary>
    /// 监护人授权状态，如未成年人且未签署家长授权，系统将锁定其进入训练
    /// </summary>
    [SugarColumn(ColumnDescription = "监护人授权状态")]
    public XyConsentStatusEnum GuardianConsentStatus { get; set; } = XyConsentStatusEnum.GuardianPending;

    /// <summary>
    /// 被试当前分配到的RCT随机分组Id（可关联具体组别）
    /// </summary>
    [SugarColumn(ColumnDescription = "RCT组Id")]
    public long? RctGroupId { get; set; }

    /// <summary>
    /// 被试当前的心理危机风险等级，支持绿/黄/橙/红四档安全等级，系统会进行分级管控
    /// </summary>
    [SugarColumn(ColumnDescription = "风险等级")]
    public XyRiskLevelEnum RiskLevel { get; set; } = XyRiskLevelEnum.Green;

    /// <summary>
    /// 被试生命周期状态，包含待激活、待知情、待基线、训练中、冻结等状态
    /// </summary>
    [SugarColumn(ColumnDescription = "被试状态")]
    public XyParticipantStatusEnum Status { get; set; } = XyParticipantStatusEnum.PendingLogin;
}

/// <summary>
/// 心忆轻训账号导入批次实体。
/// 追踪每次批量导入被试时的整体数据和操作结果。
/// </summary>
[SugarTable("xy_account_batch", "心忆轻训账号批次表")]
public class XyAccountBatch : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 批次号，系统自动生成，以 XYB 开头
    /// </summary>
    [SugarColumn(ColumnDescription = "批次号", Length = 64)]
    [Required, MaxLength(64)]
    public string BatchNo { get; set; }

    /// <summary>
    /// 导入目标项目Id
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 导入目标学校Id
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 该批次请求导入的账号总数
    /// </summary>
    [SugarColumn(ColumnDescription = "导入总数")]
    public int TotalCount { get; set; }

    /// <summary>
    /// 成功入库并开通的用户数
    /// </summary>
    [SugarColumn(ColumnDescription = "成功数")]
    public int SuccessCount { get; set; }

    /// <summary>
    /// 校验失败、冲突未导入的用户数
    /// </summary>
    [SugarColumn(ColumnDescription = "失败数")]
    public int FailedCount { get; set; }
}

/// <summary>
/// 心忆轻训知情同意模板实体。
/// 存储伦理审查通过的各个版本的知情同意书。
/// </summary>
[SugarTable("xy_consent_template", "心忆轻训知情同意模板表")]
public class XyConsentTemplate : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 模板标题，如“心忆认知干预项目被试知情同意书”
    /// </summary>
    [SugarColumn(ColumnDescription = "模板标题", Length = 128)]
    [Required, MaxLength(128)]
    public string Title { get; set; }

    /// <summary>
    /// 伦理审查备案的版本号，如 "v1.0.26"
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [Required, MaxLength(32)]
    public string Version { get; set; }

    /// <summary>
    /// 正文文本内容，包含研究目的、步骤、风险、权益说明
    /// </summary>
    [SugarColumn(ColumnDescription = "正文内容", ColumnDataType = "text")]
    [Required]
    public string Content { get; set; }

    /// <summary>
    /// 是否为当前推荐或启用的签署版本
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训知情同意书正式签署记录实体。
/// 保留签署时的数字摘要，确保伦理合规证据链完整。
/// </summary>
[SugarTable("xy_consent_record", "心忆轻训知情同意签署记录表")]
public class XyConsentRecord : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 签署被试的档案Id
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 关联签署的模板Id
    /// </summary>
    [SugarColumn(ColumnDescription = "模板Id")]
    public long TemplateId { get; set; }

    /// <summary>
    /// 签署时模板的版本号快照
    /// </summary>
    [SugarColumn(ColumnDescription = "模板版本", Length = 32)]
    [MaxLength(32)]
    public string TemplateVersion { get; set; }

    /// <summary>
    /// 签署状态：已签署/已撤回等
    /// </summary>
    [SugarColumn(ColumnDescription = "签署状态")]
    public XyConsentStatusEnum Status { get; set; } = XyConsentStatusEnum.Signed;

    /// <summary>
    /// 签署时间戳
    /// </summary>
    [SugarColumn(ColumnDescription = "签署时间")]
    public DateTime SignedTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 数字摘要/哈希特征码，用于校验签署行为未被篡改
    /// </summary>
    [SugarColumn(ColumnDescription = "签署指纹", Length = 128)]
    [MaxLength(128)]
    public string SignatureHash { get; set; }
}

/// <summary>
/// 心忆轻训未成年被试的家长/监护人授权实体。
/// 用于存储线下家长授权书文件的关联或线上家长确认记录。
/// </summary>
[SugarTable("xy_guardian_consent", "心忆轻训监护人授权表")]
public class XyGuardianConsent : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 被试档案Id
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 监护人姓名（界面展示和查询时需要执行名字遮罩，如“张*三”）
    /// </summary>
    [SugarColumn(ColumnDescription = "监护人姓名，敏感字段需脱敏展示", Length = 64)]
    [MaxLength(64)]
    public string GuardianName { get; set; }

    /// <summary>
    /// 线下上传的授权书扫描件/照片对应的系统文件Id
    /// </summary>
    [SugarColumn(ColumnDescription = "授权文件Id")]
    public long? FileId { get; set; }

    /// <summary>
    /// 家长授权状态
    /// </summary>
    [SugarColumn(ColumnDescription = "授权状态")]
    public XyConsentStatusEnum Status { get; set; } = XyConsentStatusEnum.GuardianPending;
}

/// <summary>
/// 心忆轻训量表定义实体。
/// 维护心理学量表的元数据和计分公式。
/// </summary>
[SugarTable("xy_scale", "心忆轻训量表定义表")]
public class XyScale : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 量表名称，例如“PHQ-9抑郁症筛查量表”
    /// </summary>
    [SugarColumn(ColumnDescription = "量表名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 量表编码，用于代码内部逻辑关联，例如 "PHQ9"
    /// </summary>
    [SugarColumn(ColumnDescription = "量表编码", Length = 64)]
    [Required, MaxLength(64)]
    public string Code { get; set; }

    /// <summary>
    /// 量表设计版本
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [MaxLength(32)]
    public string Version { get; set; }

    /// <summary>
    /// 计分规则JSON。定义各个维度的题目映射、反向计分及风险切点分值
    /// </summary>
    [SugarColumn(ColumnDescription = "计分规则JSON", ColumnDataType = "text", IsNullable = true)]
    public string ScoringRuleJson { get; set; }

    /// <summary>
    /// 是否启用该量表
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训量表题目实体。
/// 包含题目的题干和维度划分信息。
/// </summary>
[SugarTable("xy_scale_question", "心忆轻训量表题目表")]
public class XyScaleQuestion : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 所属量表Id
    /// </summary>
    [SugarColumn(ColumnDescription = "量表Id")]
    public long ScaleId { get; set; }

    /// <summary>
    /// 题目的显示顺序或序号
    /// </summary>
    [SugarColumn(ColumnDescription = "题号")]
    public int SortNo { get; set; }

    /// <summary>
    /// 题目文字描述，例如“在过去两周里，你感到心情低落、沮丧或绝望吗？”
    /// </summary>
    [SugarColumn(ColumnDescription = "题干", Length = 512)]
    [Required, MaxLength(512)]
    public string QuestionText { get; set; }

    /// <summary>
    /// 题目归属的子维度，如“认知抑制”、“抑郁情绪”
    /// </summary>
    [SugarColumn(ColumnDescription = "维度", Length = 64)]
    [MaxLength(64)]
    public string Dimension { get; set; }

    /// <summary>
    /// 是否需要反向计分（若为真，算分时按总分做减法转换）
    /// </summary>
    [SugarColumn(ColumnDescription = "是否反向计分")]
    public bool IsReverseScored { get; set; }
}

/// <summary>
/// 心忆轻训量表题目选项实体。
/// 定义选项的文案和分值映射。
/// </summary>
[SugarTable("xy_scale_option", "心忆轻训量表选项表")]
public class XyScaleOption : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的量表题目Id
    /// </summary>
    [SugarColumn(ColumnDescription = "题目Id")]
    public long QuestionId { get; set; }

    /// <summary>
    /// 选项文案，例如“完全没有”、“有几天”、“有一半以上时间”
    /// </summary>
    [SugarColumn(ColumnDescription = "选项文本", Length = 256)]
    [Required, MaxLength(256)]
    public string OptionText { get; set; }

    /// <summary>
    /// 选择该选项对应的基本分值
    /// </summary>
    [SugarColumn(ColumnDescription = "选项分值")]
    public decimal Score { get; set; }

    /// <summary>
    /// 选项的排序权重
    /// </summary>
    [SugarColumn(ColumnDescription = "排序")]
    public int SortNo { get; set; }
}

/// <summary>
/// 心忆轻训量表提交汇总记录实体。
/// 保存每次答卷后的原始总分、非诊断化安全反馈文案。
/// </summary>
[SugarTable("xy_scale_response", "心忆轻训量表提交汇总表")]
public class XyScaleResponse : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 答题被试的档案Id
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 提交的量表Id
    /// </summary>
    [SugarColumn(ColumnDescription = "量表Id")]
    public long ScaleId { get; set; }

    /// <summary>
    /// 提交量表所处的测评时点（如 T0基线、T1中测、每周监测）
    /// </summary>
    [SugarColumn(ColumnDescription = "测评时点")]
    public XyScaleTimePointEnum TimePoint { get; set; }

    /// <summary>
    /// 答题的计算总分（在提交时由服务层累加得出）
    /// </summary>
    [SugarColumn(ColumnDescription = "总分")]
    public decimal TotalScore { get; set; }

    /// <summary>
    /// 针对被试情绪状态的脱敏、鼓励或微干预倾向非诊断化反馈文案
    /// </summary>
    [SugarColumn(ColumnDescription = "非诊断化反馈", Length = 512)]
    [MaxLength(512)]
    public string Feedback { get; set; }

    /// <summary>
    /// 正式完成并上报的时间
    /// </summary>
    [SugarColumn(ColumnDescription = "提交时间")]
    public DateTime SubmittedTime { get; set; } = DateTime.Now;
}

/// <summary>
/// 心忆轻训量表答题明细数据实体。
/// 保留被试对每个题目做出的具体选项和当时的直接计分。
/// </summary>
[SugarTable("xy_scale_answer", "心忆轻训量表答案明细表")]
public class XyScaleAnswer : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的量表测评响应主记录Id
    /// </summary>
    [SugarColumn(ColumnDescription = "响应Id")]
    public long ResponseId { get; set; }

    /// <summary>
    /// 答卷对应的题目Id
    /// </summary>
    [SugarColumn(ColumnDescription = "题目Id")]
    public long QuestionId { get; set; }

    /// <summary>
    /// 选择的选项Id（部分手写或开放题可为空）
    /// </summary>
    [SugarColumn(ColumnDescription = "选项Id")]
    public long? OptionId { get; set; }

    /// <summary>
    /// 该题最终的得分情况
    /// </summary>
    [SugarColumn(ColumnDescription = "得分")]
    public decimal Score { get; set; }
}

/// <summary>
/// 心忆轻训干预与认知训练任务实体。
/// 用于定义各种训练（如N-back, Stroop）的前端交互参数与算法参数。
/// </summary>
[SugarTable("xy_training_task", "心忆轻训训练任务表")]
public class XyTrainingTask : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 任务名称，如“双维N-back数字训练”
    /// </summary>
    [SugarColumn(ColumnDescription = "任务名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 认知任务类型，标识具体的交互逻辑
    /// </summary>
    [SugarColumn(ColumnDescription = "任务类型")]
    public XyTaskTypeEnum TaskType { get; set; }

    /// <summary>
    /// 训练任务前端展示与交互的版本号
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [MaxLength(32)]
    public string Version { get; set; }

    /// <summary>
    /// 基础训练参数JSON（如反应限时、刺激呈现时间、练习Trial数量等）
    /// </summary>
    [SugarColumn(ColumnDescription = "任务参数JSON", ColumnDataType = "text", IsNullable = true)]
    public string ParamsJson { get; set; }

    /// <summary>
    /// 难度阶梯与动态自适应算法规则JSON，如正确率>90%升阶、<75%降阶
    /// </summary>
    [SugarColumn(ColumnDescription = "难度规则JSON", ColumnDataType = "text", IsNullable = true)]
    public string DifficultyRuleJson { get; set; }

    /// <summary>
    /// 该任务是否可用
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训训练计划实体。
/// 计划指定被试在多长的时间周期内、每天应该完成什么任务。
/// </summary>
[SugarTable("xy_training_plan", "心忆轻训训练计划表")]
public class XyTrainingPlan : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 计划名称，如“8周双工作记忆干预方案”
    /// </summary>
    [SugarColumn(ColumnDescription = "计划名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 挂载的科研干预项目Id
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 指定的被试Id。如果为空，则表示该计划是整个科研项目下的所有被试的默认计划
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id，为空则为项目默认计划")]
    public long? ParticipantId { get; set; }

    /// <summary>
    /// 计划允许开始训练的执行日期
    /// </summary>
    [SugarColumn(ColumnDescription = "开始日期")]
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// 计划结束的截止日期
    /// </summary>
    [SugarColumn(ColumnDescription = "结束日期")]
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// 该计划是否启用
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训训练计划关联具体任务实体。
/// 约定计划中某一天对应的具体训练科目。
/// </summary>
[SugarTable("xy_training_plan_item", "心忆轻训训练计划条目表")]
public class XyTrainingPlanItem : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的训练计划Id
    /// </summary>
    [SugarColumn(ColumnDescription = "计划Id")]
    public long PlanId { get; set; }

    /// <summary>
    /// 训练任务Id
    /// </summary>
    [SugarColumn(ColumnDescription = "训练任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 计划执行的天数序号，例如 Day 1 对应数值 1，Day 2 对应 2
    /// </summary>
    [SugarColumn(ColumnDescription = "计划日序号")]
    public int DayNo { get; set; }

    /// <summary>
    /// 同一天内的多个训练项目的排序权重
    /// </summary>
    [SugarColumn(ColumnDescription = "排序")]
    public int SortNo { get; set; }
}

/// <summary>
/// 心忆轻训认知训练刺激材料实体。
/// 存储带有情绪极性、用于Stroop等实验性认知训练的特定背景、文字或图片。
/// </summary>
[SugarTable("xy_stimulus_material", "心忆轻训刺激材料表")]
public class XyStimulusMaterial : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 材料对应的训练任务Id
    /// </summary>
    [SugarColumn(ColumnDescription = "任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 材料展现分类，如“正性文字”、“负性图片”、“几何图形”
    /// </summary>
    [SugarColumn(ColumnDescription = "材料类型", Length = 64)]
    [MaxLength(64)]
    public string MaterialType { get; set; }

    /// <summary>
    /// 材料具体的文本刺激内容，或图片/音效资源文件链接
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激内容", Length = 512)]
    [MaxLength(512)]
    public string Content { get; set; }

    /// <summary>
    /// 情绪效价参数（Valence），在心理学干预中用于衡量情绪唤醒或性质，如“愉快”、“悲伤”
    /// </summary>
    [SugarColumn(ColumnDescription = "情绪效价", Length = 32)]
    [MaxLength(32)]
    public string Valence { get; set; }

    /// <summary>
    /// 该材料是否启用
    /// </summary>
    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训训练单元（Session）实体。
/// 对应被试每天打开网页完成一次干预的汇总成绩单及性能遥测。
/// </summary>
[SugarTable("xy_training_session", "心忆轻训训练Session表")]
[SugarIndex("idx_xy_training_session_participant", nameof(ParticipantId), OrderByType.Asc)]
[SugarIndex("idx_xy_training_session_task", nameof(TaskId), OrderByType.Asc)]
public class XyTrainingSession : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 被试的档案Id
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 关联的科研项目Id
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 进行的训练任务Id
    /// </summary>
    [SugarColumn(ColumnDescription = "任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 任务类型（Stroop、Nback等）
    /// </summary>
    [SugarColumn(ColumnDescription = "任务类型")]
    public XyTaskTypeEnum TaskType { get; set; }

    /// <summary>
    /// 本次训练的实际启动时间
    /// </summary>
    [SugarColumn(ColumnDescription = "开始时间")]
    public DateTime StartTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 训练结束或上传时间
    /// </summary>
    [SugarColumn(ColumnDescription = "结束时间")]
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 该Session中有效反应答题(Trial)总数
    /// </summary>
    [SugarColumn(ColumnDescription = "Trial总数")]
    public int TotalTrialsCount { get; set; }

    /// <summary>
    /// 被试做出正确反应的答题数
    /// </summary>
    [SugarColumn(ColumnDescription = "正确Trial数")]
    public int CorrectTrialsCount { get; set; }

    /// <summary>
    /// 整个Session内被试做出按键反应的平均耗时（单位：毫秒）
    /// </summary>
    [SugarColumn(ColumnDescription = "平均反应时")]
    public decimal AverageReactionTime { get; set; }

    /// <summary>
    /// 开始训练时，前端采集的浏览器硬件与设备检测环境快照JSON（如分辨率、按键测试）
    /// </summary>
    [SugarColumn(ColumnDescription = "设备检测快照JSON", ColumnDataType = "text", IsNullable = true)]
    public string DeviceCheckSnapshotJson { get; set; }

    /// <summary>
    /// 答题环境防作弊与质量监测遥测数据，包含切屏次数、丢帧频次等JSON
    /// </summary>
    [SugarColumn(ColumnDescription = "质量遥测JSON", ColumnDataType = "text", IsNullable = true)]
    public string QualityTelemetryJson { get; set; }

    /// <summary>
    /// 训练Session所处的流转状态：已开始、已上传、已完成结算、异常中断等
    /// </summary>
    [SugarColumn(ColumnDescription = "Session状态")]
    public XySessionStatusEnum Status { get; set; } = XySessionStatusEnum.Started;
}

/// <summary>
/// 心忆轻训训练单次交互明细（Trial）数据实体。
/// 供科研人员导出，进行毫秒级别的认知反应时和行为防作弊深度挖掘。
/// </summary>
[SugarTable("xy_training_trial", "心忆轻训训练Trial明细表")]
[SugarIndex("idx_xy_training_trial_session", nameof(SessionId), OrderByType.Asc, nameof(TrialIndex), OrderByType.Asc, true)]
[SugarIndex("idx_xy_training_trial_participant", nameof(ParticipantId), OrderByType.Asc)]
public class XyTrainingTrial : EntityBaseId
{
    /// <summary>
    /// 关联的父训练Session主键Id
    /// </summary>
    [SugarColumn(ColumnDescription = "SessionId")]
    public long SessionId { get; set; }

    /// <summary>
    /// 被试档案Id
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 进行的训练任务Id
    /// </summary>
    [SugarColumn(ColumnDescription = "任务Id")]
    public long TaskId { get; set; }

    /// <summary>
    /// 该Trial在本次Session中的发生序号（零基索引）
    /// </summary>
    [SugarColumn(ColumnDescription = "Trial序号")]
    public int TrialIndex { get; set; }

    /// <summary>
    /// 试验性质划分，如“练习(Practice)”、“正式测验(Test)”
    /// </summary>
    [SugarColumn(ColumnDescription = "Trial类型", Length = 64)]
    [MaxLength(64)]
    public string TrialType { get; set; }

    /// <summary>
    /// 关联展现的情绪刺激材料Id
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激材料Id")]
    public long? StimulusId { get; set; }

    /// <summary>
    /// 当前Trial系统自适应分配的难度阶梯，如 N-back 任务中的“2-back”
    /// </summary>
    [SugarColumn(ColumnDescription = "难度", Length = 32)]
    [MaxLength(32)]
    public string DifficultyLevel { get; set; }

    /// <summary>
    /// 刺激类型分类，如 "Target" (匹配项), "Non-Target" (干扰项)
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激类型", Length = 64)]
    [MaxLength(64)]
    public string StimulusType { get; set; }

    /// <summary>
    /// 刺激内容快照文案（如呈现出的英文字母 "F"，或数字 "5"）
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激内容", Length = 256)]
    [MaxLength(256)]
    public string StimulusContent { get; set; }

    /// <summary>
    /// 扩展刺激属性特征JSON，供复杂的定制研究分析
    /// </summary>
    [SugarColumn(ColumnDescription = "刺激载荷JSON", ColumnDataType = "text", IsNullable = true)]
    public string StimulusPayloadJson { get; set; }

    /// <summary>
    /// 计划刺激渲染展现毫秒级时间戳（前端本地高精度时钟，如 performance.now()）
    /// </summary>
    public double ScheduledShowTime { get; set; }

    /// <summary>
    /// 实际刺激渲染展现毫秒级高精度时间戳
    /// </summary>
    public double ActualShowTime { get; set; }

    /// <summary>
    /// 渲染时间误差（实际展现时间 - 计划展现时间），心理学实验防作弊验证
    /// </summary>
    public double TimingErrorMs { get; set; }

    /// <summary>
    /// 触发按键反应的前端毫秒高精度时间戳
    /// </summary>
    public double ResponseTime { get; set; }

    /// <summary>
    /// 反应耗时（毫秒数），心理学测查的核心数据指标
    /// </summary>
    public double ReactionTimeMs { get; set; }

    /// <summary>
    /// 被试做出的键盘或按键代码，例如 "KeyJ", "Space"
    /// </summary>
    [SugarColumn(ColumnDescription = "按键", Length = 32)]
    [MaxLength(32)]
    public string KeyPressed { get; set; }

    /// <summary>
    /// 是否回答/做出的反应正确
    /// </summary>
    public bool IsCorrect { get; set; }

    /// <summary>
    /// 被试在规定时限内是否没有任何操作（未作答）
    /// </summary>
    public bool IsTimeout { get; set; }

    /// <summary>
    /// 答题期间是否发生浏览器窗口失焦事件
    /// </summary>
    public bool IsFocusLost { get; set; }

    /// <summary>
    /// 答题期间是否发生浏览器切入后台或隐藏
    /// </summary>
    public bool IsVisibilityHidden { get; set; }

    /// <summary>
    /// 答题期间是否擅自退出了强制全屏模式
    /// </summary>
    public bool IsFullscreenExit { get; set; }

    /// <summary>
    /// 该帧展现是否超过阈值（如卡顿帧），可能破坏心理学阈下刺激控制
    /// </summary>
    public bool IsLongFrame { get; set; }

    /// <summary>
    /// 是否为有效科研答题记录（如发生严重切屏、作弊等会被标为无效，不纳入统计）
    /// </summary>
    public bool IsValidTrial { get; set; } = true;

    /// <summary>
    /// 无效作答的具体原因判定描述，如 "FocusLostCountExceeded"
    /// </summary>
    [SugarColumn(ColumnDescription = "无效原因", Length = 128)]
    [MaxLength(128)]
    public string InvalidReason { get; set; }
}

/// <summary>
/// 心忆轻训训练质量遥测事件实体。
/// 异步保存被试切屏、丢帧等影响实验效度的非关键时序行为。
/// </summary>
[SugarTable("xy_training_quality_event", "心忆轻训训练质量事件表")]
public class XyTrainingQualityEvent : EntityBaseId
{
    /// <summary>
    /// 关联的训练SessionId
    /// </summary>
    public long SessionId { get; set; }

    /// <summary>
    /// 被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 事件类型编码，如 "Blur" (失焦), "Resize" (缩放窗口), "FpsDrop" (严重掉帧)
    /// </summary>
    [SugarColumn(ColumnDescription = "事件类型", Length = 64)]
    public string EventType { get; set; }

    /// <summary>
    /// 事件发生的时间戳
    /// </summary>
    [SugarColumn(ColumnDescription = "事件时间")]
    public DateTime EventTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 事件详细现场数据（如切出前时长、FPS丢包数据）JSON
    /// </summary>
    [SugarColumn(ColumnDescription = "事件载荷JSON", ColumnDataType = "text", IsNullable = true)]
    public string PayloadJson { get; set; }
}

/// <summary>
/// 随机对照试验（RCT）分组定义实体。
/// 用于定义被试的分配比率、双盲试验的物理标签及盲态锁定。
/// </summary>
[SugarTable("xy_rct_group", "心忆轻训RCT组别表")]
public class XyRctGroup : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 所属的科研项目Id
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 分组业务编码，如 "Training" (干预组), "ActiveControl" (主动对照组)
    /// </summary>
    [SugarColumn(ColumnDescription = "组别编码", Length = 32)]
    public string GroupCode { get; set; }

    /// <summary>
    /// RCT双盲设计时的盲态掩码标签，例如“A组”、“B组”（遮蔽真实功能属性）
    /// </summary>
    [SugarColumn(ColumnDescription = "盲态标签", Length = 32)]
    public string BlindLabel { get; set; }

    /// <summary>
    /// 在随机化中的分配权重比值，例如比例设为 2 表示在随机算法中拥有双倍入组机率
    /// </summary>
    [SugarColumn(ColumnDescription = "分组比例")]
    public int Ratio { get; set; } = 1;

    /// <summary>
    /// 该分组的方案与随机种子是否已锁定，防止中途恶意调配
    /// </summary>
    public bool IsLocked { get; set; }
}

/// <summary>
/// 心忆轻训随机分组生成历史实体。
/// 保留随机化的过程证据（算法、分层变量、生成的伪随机种子）。
/// </summary>
[SugarTable("xy_randomization_record", "心忆轻训随机分组记录表")]
public class XyRandomizationRecord : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 项目Id
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 被随机化分组的被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 最终随机分配结果对应的RCT组别Id
    /// </summary>
    public long GroupId { get; set; }

    /// <summary>
    /// 本次计算所用随机算法伪随机数种子快照，确保科学实验的可复现性
    /// </summary>
    [SugarColumn(ColumnDescription = "随机种子", Length = 64)]
    public string RandomSeed { get; set; }

    /// <summary>
    /// 决定随机分组时使用的卡方分层协变量快照，如 {"gender":"Male", "age":13} JSON
    /// </summary>
    [SugarColumn(ColumnDescription = "分层变量JSON", ColumnDataType = "text", IsNullable = true)]
    public string StratifyJson { get; set; }
}

/// <summary>
/// 心忆轻训主动对照组阅读物内容实体。
/// 为非实验干预组（主动对照组）提供的匹配负荷量但非干预性质的轻度阅读短文。
/// </summary>
[SugarTable("xy_control_content", "心忆轻训主动对照内容表")]
public class XyControlContent : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 挂载的对照科研项目Id
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 对照阅读物标题，如“小行星的发现历史”
    /// </summary>
    [SugarColumn(ColumnDescription = "标题", Length = 128)]
    public string Title { get; set; }

    /// <summary>
    /// 用于前端展示渲染的富文本或纯文本短文内容
    /// </summary>
    [SugarColumn(ColumnDescription = "内容", ColumnDataType = "text")]
    public string Content { get; set; }

    /// <summary>
    /// 是否对外启用可读
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训积分发放配置规则实体。
/// 鼓励学生被试按时完成干预任务，提供每日上限控制。
/// </summary>
[SugarTable("xy_point_rule", "心忆轻训积分规则表")]
public class XyPointRule : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 规则业务编码，如 "DailyTraining" (每日训练), "ScaleSubmit" (测评提交)
    /// </summary>
    [SugarColumn(ColumnDescription = "规则编码", Length = 64)]
    public string Code { get; set; }

    /// <summary>
    /// 规则中文解释名称，如“完成每日训练”
    /// </summary>
    [SugarColumn(ColumnDescription = "规则名称", Length = 128)]
    public string Name { get; set; }

    /// <summary>
    /// 触发该动作发放的虚拟成长分值
    /// </summary>
    public int Points { get; set; }

    /// <summary>
    /// 该积分规则在一天内发放的最大积分上限，防刷积分
    /// </summary>
    public int DailyLimit { get; set; }

    /// <summary>
    /// 积分规则是否启用
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训被试积分变动明细流水账。
/// 用于支撑前端个人中心的学生成长积分布局。
/// </summary>
[SugarTable("xy_point_ledger", "心忆轻训积分流水表")]
public class XyPointLedger : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 积分变动数额（正数加分，负数扣减）
    /// </summary>
    public int Points { get; set; }

    /// <summary>
    /// 触发积分的业务源类型，如 "TrainingSession" (训练), "BadgeAward" (获得勋章)
    /// </summary>
    [SugarColumn(ColumnDescription = "来源类型", Length = 64)]
    public string SourceType { get; set; }

    /// <summary>
    /// 对应业务变动的具体记录主键Id（如 SessionId）
    /// </summary>
    public long? SourceId { get; set; }
}

/// <summary>
/// 心忆轻训虚拟荣誉勋章表。
/// 存放系统内预设的游戏化激励勋章。
/// </summary>
[SugarTable("xy_badge", "心忆轻训勋章表")]
public class XyBadge : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 勋章名称，如“坚持不懈”、“反应大师”
    /// </summary>
    [SugarColumn(ColumnDescription = "勋章名称", Length = 128)]
    public string Name { get; set; }

    /// <summary>
    /// 勋章触发机制规则定义JSON，如连续登录5天、平均反应时小于300ms等条件
    /// </summary>
    [SugarColumn(ColumnDescription = "条件JSON", ColumnDataType = "text", IsNullable = true)]
    public string RuleJson { get; set; }

    /// <summary>
    /// 该鼓励勋章是否开启授予
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 被试已经荣获的虚拟激励勋章关联实体。
/// </summary>
[SugarTable("xy_user_badge", "心忆轻训用户勋章表")]
public class XyUserBadge : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 获得勋章的被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 获得的勋章Id
    /// </summary>
    public long BadgeId { get; set; }

    /// <summary>
    /// 正式触发并荣获该勋章的时间
    /// </summary>
    public DateTime EarnedTime { get; set; } = DateTime.Now;
}

/// <summary>
/// 心忆轻训安全风险分级判定规则实体。
/// 根据量表总分、特定抑郁/危机倾向选项，自动判定被试的心理危机风险级别。
/// </summary>
[SugarTable("xy_risk_rule", "心忆轻训风险规则表")]
public class XyRiskRule : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 风险判别规则名称，如“BDI量表严重危机判定”
    /// </summary>
    [SugarColumn(ColumnDescription = "规则名称", Length = 128)]
    public string Name { get; set; }

    /// <summary>
    /// 该规则成立时，触发的预警心理风险等级（黄/橙/红）
    /// </summary>
    public XyRiskLevelEnum RiskLevel { get; set; }

    /// <summary>
    /// 危机逻辑规则JSON。配置如 “Q9 >= 2” (第九题得分大于等于2分) 或 “TotalScore >= 20” 自动触发
    /// </summary>
    [SugarColumn(ColumnDescription = "规则配置JSON", ColumnDataType = "text", IsNullable = true)]
    public string RuleJson { get; set; }

    /// <summary>
    /// 该风险判定逻辑是否处于激活状态
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// 心忆轻训被试心理风险安全预警警报实体。
/// 一旦被试提交量表触发规则，自动在此表落地一条待处理的警报，同时推送给指定老师。
/// </summary>
[SugarTable("xy_risk_alert", "心忆轻训风险预警表")]
public class XyRiskAlert : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 发生心理危机的被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 触发风险的判断规则Id
    /// </summary>
    public long? RuleId { get; set; }

    /// <summary>
    /// 系统判定触发警报的风险等级（黄/橙/红）
    /// </summary>
    public XyRiskLevelEnum RiskLevel { get; set; }

    /// <summary>
    /// 警报触发的底层数据原因，如“SDS抑郁自我量表总分超出中度危机值”
    /// </summary>
    [SugarColumn(ColumnDescription = "触发原因", Length = 512)]
    public string TriggerReason { get; set; }

    /// <summary>
    /// 该警报审核/流转处理状态，支持待处理、已处理面谈、已医院转介、关闭
    /// </summary>
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;

    /// <summary>
    /// 警报首次发生的写入时间
    /// </summary>
    public DateTime TriggerTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 心理教师或后台处理该预警并解除或转介的结案时间
    /// </summary>
    public DateTime? ProcessedTime { get; set; }
}

/// <summary>
/// 心理教师或咨询师对风险警报进行的日常面谈、跟进辅导记录实体。
/// </summary>
[SugarTable("xy_followup_record", "心忆轻训跟进记录表")]
public class XyFollowupRecord : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的心理预警警报Id
    /// </summary>
    public long AlertId { get; set; }

    /// <summary>
    /// 被处理被试的档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 沟通或跟进方式，例如 1-当面访谈，2-电话家访，3-线上干预
    /// </summary>
    [SugarColumn(ColumnDescription = "跟进方式")]
    public int FollowupMethod { get; set; }

    /// <summary>
    /// 详细的面谈心理评估摘要（敏感字段，合规和数据库传输需高级管控）
    /// </summary>
    [SugarColumn(ColumnDescription = "面谈摘要，敏感字段", ColumnDataType = "text", IsNullable = true)]
    public string InterviewSummary { get; set; }

    /// <summary>
    /// 计划的下次复核或观察回访日期
    /// </summary>
    public DateTime? RecheckTime { get; set; }
}

/// <summary>
/// 心忆轻训专业医疗或医院转介申请单记录实体。
/// 当发生高级红色级别危机，心理老师决定将学生转介给专业精神卫生医疗机构时的伦理和过程档案。
/// </summary>
[SugarTable("xy_referral_record", "心忆轻训转介记录表")]
public class XyReferralRecord : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 转介目标学生档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 关联并引发转介的心理危机警报Id
    /// </summary>
    public long? AlertId { get; set; }

    /// <summary>
    /// 建议转介去的医院或心理咨询中心名称
    /// </summary>
    [SugarColumn(ColumnDescription = "转介去向", Length = 128)]
    public string ReferralTo { get; set; }

    /// <summary>
    /// 教师填写的转介前置辅导说明、家长知情确认备注
    /// </summary>
    [SugarColumn(ColumnDescription = "转介说明", Length = 512)]
    public string Remark { get; set; }
}

/// <summary>
/// 心忆轻训系统内消息通知实体。
/// 用于主动通知心理教师新发生的危机，或向学生推送知情失效需重签的消息。
/// </summary>
[SugarTable("xy_notification", "心忆轻训通知表")]
public class XyNotification : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 接收通知的系统用户Id
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 消息标题，如“新触发被试橙色心理风险预警”
    /// </summary>
    [SugarColumn(ColumnDescription = "标题", Length = 128)]
    public string Title { get; set; }

    /// <summary>
    /// 详细的提示内容
    /// </summary>
    [SugarColumn(ColumnDescription = "内容", Length = 512)]
    public string Content { get; set; }

    /// <summary>
    /// 接收人是否已读
    /// </summary>
    public bool IsRead { get; set; }
}

/// <summary>
/// 被试训练与心理测评科学阶段总结报告实体。
/// 定期通过统计任务和量表反应时为科研和个人提供反馈。
/// </summary>
[SugarTable("xy_report", "心忆轻训报告表")]
public class XyReport : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 所属科研项目Id
    /// </summary>
    public long? ProjectId { get; set; }

    /// <summary>
    /// 报告类型：如 "Weekly" (周报), "T1Midterm" (中测评估报告)
    /// </summary>
    [SugarColumn(ColumnDescription = "报告类型", Length = 64)]
    public string ReportType { get; set; }

    /// <summary>
    /// 报告可视化图表及成绩各项维度的结果结构化JSON
    /// </summary>
    [SugarColumn(ColumnDescription = "报告内容JSON", ColumnDataType = "text", IsNullable = true)]
    public string ReportJson { get; set; }
}

/// <summary>
/// 后台科研大数据批量导出任务实体。
/// 为符合知情同意和GCP伦理安全规范，任何项目导出必须生成此记录，由合规审批人授权后执行。
/// </summary>
[SugarTable("xy_export_job", "心忆轻训导出任务表")]
public class XyExportJob : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 导出目标科研项目Id
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 导出数据集分类，如 "ParticipantInfo" (被试档案), "TrainingTrialDetails" (毫秒答题明细数据)
    /// </summary>
    [SugarColumn(ColumnDescription = "数据集类型", Length = 64)]
    public string DatasetType { get; set; }

    /// <summary>
    /// 申请导出人员填写的合理使用说明和科研项目目的
    /// </summary>
    [SugarColumn(ColumnDescription = "申请原因", Length = 512)]
    public string ApplyReason { get; set; }

    /// <summary>
    /// 导出任务审核状态：待审核、通过、拒绝、生成中、已生成
    /// </summary>
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;

    /// <summary>
    /// 导出的数据下载包对研究人员临时开放的可下载失效时间
    /// </summary>
    public DateTime? ExpireTime { get; set; }

    /// <summary>
    /// 导出任务生成后的受控文件地址。首期落本地静态目录，后续可替换为私有 OSS 对象 Key。
    /// </summary>
    [SugarColumn(ColumnDescription = "导出文件地址", Length = 512, IsNullable = true)]
    public string FileUrl { get; set; }
}

/// <summary>
/// 科研数据导出包的实际下载审计日志。
/// 用于确保在发生数据泄露时，能追溯出数据包的去向和下载环境（IP、时间）。
/// </summary>
[SugarTable("xy_export_download_log", "心忆轻训导出下载日志表")]
public class XyExportDownloadLog : EntityBaseId
{
    /// <summary>
    /// 关联的导出审批任务Id
    /// </summary>
    public long ExportJobId { get; set; }

    /// <summary>
    /// 下载人的系统用户Id
    /// </summary>
    public long DownloadUserId { get; set; }

    /// <summary>
    /// 实际开始下载的文件时间戳
    /// </summary>
    public DateTime DownloadTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 执行下载的客户端主机IP地址
    /// </summary>
    [SugarColumn(ColumnDescription = "下载IP", Length = 64)]
    public string IpAddress { get; set; }
}

/// <summary>
/// 个人信息隐私删除、导出或中途退出申请记录实体。
/// 用于满足 GDPR/中国数据安全法 等“被遗忘权”和“知情权”合规性要求。
/// </summary>
[SugarTable("xy_data_request", "心忆轻训个人数据申请表")]
public class XyDataRequest : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 发起请求的被试档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 请求类型，支持：导出个人所有数据明细、删除个人数据（去标识化）、中途退出干预研究
    /// </summary>
    public XyDataRequestTypeEnum RequestType { get; set; }

    /// <summary>
    /// 被试或家长陈述的退组/删除原因
    /// </summary>
    [SugarColumn(ColumnDescription = "申请原因", Length = 512)]
    public string Reason { get; set; }

    /// <summary>
    /// 请求的合规审核处理状态
    /// </summary>
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;
}

/// <summary>
/// 科研项目锁库管理表。
/// 用于在大数据分析或论文成文前锁定项目历史数据，防止事后对测验和训练结果恶意篡改。
/// </summary>
[SugarTable("xy_data_lock", "心忆轻训数据锁库表")]
public class XyDataLock : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 锁定的目标科研项目Id
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 锁定版本标识，通常标记版本特征，如 "Lock-2026-Baseline"
    /// </summary>
    [SugarColumn(ColumnDescription = "锁库版本", Length = 64)]
    public string LockVersion { get; set; }

    /// <summary>
    /// 锁库时，全项目关联核心数据（如Session、Trial数额）计算得出的全局 SHA256 哈希指纹
    /// </summary>
    [SugarColumn(ColumnDescription = "SHA256摘要", Length = 128)]
    public string HashSha256 { get; set; }

    /// <summary>
    /// 执行数据锁定的学术原因说明
    /// </summary>
    [SugarColumn(ColumnDescription = "锁库原因", Length = 512)]
    public string LockReason { get; set; }

    /// <summary>
    /// 是否处于封锁禁止写入状态
    /// </summary>
    public bool IsLocked { get; set; } = true;
}

/// <summary>
/// 心忆轻训系统核心审计事件日志实体。
/// 追踪特权人员创建账号、合规通过、下载敏感数据、学生检测设备等核心动作的快照证据。
/// </summary>
[SugarTable("xy_audit_event", "心忆轻训审计事件表")]
public class XyAuditEvent : EntityBaseId
{
    /// <summary>
    /// 操作发起人的用户Id（如果为系统自动触发则可空）
    /// </summary>
    public long? UserId { get; set; }

    /// <summary>
    /// 受影响被试的档案Id（若相关）
    /// </summary>
    public long? ParticipantId { get; set; }

    /// <summary>
    /// 受影响科研项目的Id（若相关）
    /// </summary>
    public long? ProjectId { get; set; }

    /// <summary>
    /// 审计动作编码，例如 "AccountCreate" (创建账号), "DeviceCheck" (设备检测), "AccountExport" (敏感导出)
    /// </summary>
    [SugarColumn(ColumnDescription = "审计动作", Length = 128)]
    public string Action { get; set; }

    /// <summary>
    /// 审计内容可读文本描述，例如“重置了被试 XY-10029 的密码”
    /// </summary>
    [SugarColumn(ColumnDescription = "审计摘要", Length = 512)]
    public string Summary { get; set; }

    /// <summary>
    /// 记录变动前后的字段差异或复杂属性快照 JSON（必要时展示需执行遮罩和脱敏）
    /// </summary>
    [SugarColumn(ColumnDescription = "审计载荷JSON", ColumnDataType = "text", IsNullable = true)]
    public string PayloadJson { get; set; }

    /// <summary>
    /// 事件发生并记录到日志的物理时间
    /// </summary>
    public DateTime EventTime { get; set; } = DateTime.Now;
}
#endif
