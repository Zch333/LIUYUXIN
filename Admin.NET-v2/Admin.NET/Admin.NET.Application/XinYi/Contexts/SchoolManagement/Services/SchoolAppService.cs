using System.ComponentModel;
using System.Text.Json;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Mapster;

namespace Admin.NET.Application;

/// <summary>
/// 管理端服务（SchoolAppService）—— 心忆轻训后台管理门面。
/// 对应 BLUE.MD 5.4.1 管理端能力，按业务能力拆分为 partial class。
/// </summary>
/// <remarks>
/// 🧩 拆分说明：
/// - SchoolAppService.cs：主类，承载仓储字段、构造函数、跨能力共享工具
/// - SchoolAppService.School.cs：学校/班级/教师管理
/// - SchoolAppService.Task.cs：训练任务与训练计划配置
/// - SchoolAppService.Scale.cs：心理量表/题目/选项配置
/// - SchoolAppService.Consent.cs：知情同意模板/家长授权管理
/// - SchoolAppService.Content.cs：刺激材料/对照内容/风险规则/审计查询
/// 
/// 拆分不改变类名、路由、端点与 DI 注册（BLUE.MD 5.4.1）。
/// 
/// 📘 partial class：
/// C# 的 partial 关键字允许将一个类的定义分散在多个文件中。
/// 编译时所有 partial 片段会被合并为一个完整的类。
/// 这里使用 partial 是为了代码组织清晰，避免单个文件过长（超过 800 行）。
/// 
/// 🔐 权限说明：
/// [XyAuthorize(XyRole.Admin)] 确保只有管理员角色的用户可以访问管理端所有接口。
/// </remarks>
[ApiDescriptionSettings("心忆轻训管理端", Name = "XyAdmin", Order = 100)]
[Route("api/xinyi/admin")]
[Authorize]
[XyAuthorize(XyRole.Admin)]
public partial class SchoolAppService : IDynamicApiController, ITransient
{
    // ---- 数据仓储字段 ----
    // SqlSugarRepository<T> 是 Furion 对 SqlSugar 的封装，
    // 提供了 CRUD、查询构建等便捷方法，并自动处理 DbContext 生命周期。
    
    /// <summary>学校实体仓储，管理 xy_school 表的读写</summary>
    private readonly SqlSugarRepository<XySchool> _schoolRep;
    /// <summary>班级实体仓储，管理 xy_class 表的读写</summary>
    private readonly SqlSugarRepository<XyClass> _classRep;
    /// <summary>研究项目实体仓储，管理 xy_project 表的读写</summary>
    private readonly SqlSugarRepository<XyProject> _projectRep;
    /// <summary>训练任务定义仓储，管理 xy_training_task 表的读写</summary>
    private readonly SqlSugarRepository<XyTrainingTask> _taskRep;
    /// <summary>训练计划仓储，管理 xy_training_plan 表的读写</summary>
    private readonly SqlSugarRepository<XyTrainingPlan> _trainingPlanRep;
    /// <summary>训练计划条目仓储，管理 xy_training_plan_item 表的读写</summary>
    private readonly SqlSugarRepository<XyTrainingPlanItem> _trainingPlanItemRep;
    /// <summary>训练会话仓储，删除配置前做引用保护（避免删除已有训练数据的任务）</summary>
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    /// <summary>量表定义仓储，管理 xy_scale 表的读写</summary>
    private readonly SqlSugarRepository<XyScale> _scaleRep;
    /// <summary>量表题目仓储，管理 xy_scale_question 表的读写</summary>
    private readonly SqlSugarRepository<XyScaleQuestion> _scaleQuestionRep;
    /// <summary>量表选项仓储，管理 xy_scale_option 表的读写</summary>
    private readonly SqlSugarRepository<XyScaleOption> _scaleOptionRep;
    /// <summary>量表答卷仓储，删除量表/题目前做引用保护</summary>
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    /// <summary>量表答案仓储，删除题目/选项前做引用保护</summary>
    private readonly SqlSugarRepository<XyScaleAnswer> _scaleAnswerRep;
    /// <summary>知情同意模板仓储，管理 xy_consent_template 表的读写</summary>
    private readonly SqlSugarRepository<XyConsentTemplate> _consentTemplateRep;
    /// <summary>知情同意签署记录仓储，模板删除前做伦理证据保护</summary>
    /// <remarks>已签署的 consent_record 是伦理合规证据，不可删除。</remarks>
    private readonly SqlSugarRepository<XyConsentRecord> _consentRecordRep;
    /// <summary>家长知情授权仓储，管理 xy_guardian_consent 表的读写</summary>
    private readonly SqlSugarRepository<XyGuardianConsent> _guardianConsentRep;
    /// <summary>训练刺激材料仓储，管理 xy_stimulus_material 表的读写</summary>
    private readonly SqlSugarRepository<XyStimulusMaterial> _stimulusRep;
    /// <summary>训练 Trial 明细仓储，删除刺激材料前做引用保护</summary>
    private readonly SqlSugarRepository<XyTrainingTrial> _trialRep;
    /// <summary>对照组阅读内容仓储，管理 xy_control_content 表的读写</summary>
    private readonly SqlSugarRepository<XyControlContent> _controlContentRep;
    /// <summary>危机风险等级规则仓储，管理 xy_risk_rule 表的读写</summary>
    private readonly SqlSugarRepository<XyRiskRule> _riskRuleRep;
    /// <summary>风险预警记录仓储，删除规则前做引用保护</summary>
    private readonly SqlSugarRepository<XyRiskAlert> _riskAlertRep;
    /// <summary>操作安全审计日志仓储，管理 xy_audit_event 表的读写</summary>
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    /// <summary>被试学生档案仓储，管理 xy_participant 表的读写</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>系统用户仓储，用于关联查询教师/班主任名称</summary>
    private readonly SqlSugarRepository<SysUser> _sysUserRep;
    /// <summary>当前操作人的身份上下文管理器，提供 UserId、TenantId 等</summary>
    /// <remarks>
    /// 📘 UserManager 是 Furion 框架提供的用户身份访问服务，
    /// 通过 HttpContext 解析 JWT Token 中的声明，获取当前登录用户信息。
    /// </remarks>
    private readonly UserManager _userManager;

    /// <summary>
    /// 构造函数 —— 由 Furion DI 容器注入所有依赖。
    /// 所有仓储都是 ITransient 生命周期，每次请求创建一个新实例。
    /// </summary>
    public SchoolAppService(
        SqlSugarRepository<XySchool> schoolRep,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XyTrainingTask> taskRep,
        SqlSugarRepository<XyTrainingPlan> trainingPlanRep,
        SqlSugarRepository<XyTrainingPlanItem> trainingPlanItemRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyScale> scaleRep,
        SqlSugarRepository<XyScaleQuestion> scaleQuestionRep,
        SqlSugarRepository<XyScaleOption> scaleOptionRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyScaleAnswer> scaleAnswerRep,
        SqlSugarRepository<XyConsentTemplate> consentTemplateRep,
        SqlSugarRepository<XyConsentRecord> consentRecordRep,
        SqlSugarRepository<XyGuardianConsent> guardianConsentRep,
        SqlSugarRepository<XyStimulusMaterial> stimulusRep,
        SqlSugarRepository<XyTrainingTrial> trialRep,
        SqlSugarRepository<XyControlContent> controlContentRep,
        SqlSugarRepository<XyRiskRule> riskRuleRep,
        SqlSugarRepository<XyRiskAlert> riskAlertRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<SysUser> sysUserRep,
        UserManager userManager)
    {
        _schoolRep = schoolRep;
        _classRep = classRep;
        _projectRep = projectRep;
        _taskRep = taskRep;
        _trainingPlanRep = trainingPlanRep;
        _trainingPlanItemRep = trainingPlanItemRep;
        _sessionRep = sessionRep;
        _scaleRep = scaleRep;
        _scaleQuestionRep = scaleQuestionRep;
        _scaleOptionRep = scaleOptionRep;
        _scaleResponseRep = scaleResponseRep;
        _scaleAnswerRep = scaleAnswerRep;
        _consentTemplateRep = consentTemplateRep;
        _consentRecordRep = consentRecordRep;
        _guardianConsentRep = guardianConsentRep;
        _stimulusRep = stimulusRep;
        _trialRep = trialRep;
        _controlContentRep = controlContentRep;
        _riskRuleRep = riskRuleRep;
        _riskAlertRep = riskAlertRep;
        _auditRep = auditRep;
        _participantRep = participantRep;
        _sysUserRep = sysUserRep;
        _userManager = userManager;
    }


    // ---- 跨能力共享工具方法 ----

    /// <summary>
    /// 验证字符串是否为合法的 JSON 格式。
    /// 用于风险规则 JSON 配置的格式校验，防止无效配置写入数据库。
    /// 使用 JsonDocument.Parse 做严格模式解析，不接受注释或 trailing comma。
    /// </summary>
    /// <param name="json">待校验的 JSON 字符串</param>
    /// <exception cref="Furion.FriendlyException.FriendlyException">JSON 格式无效时抛出</exception>
    private static void ValidateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        using var _ = JsonDocument.Parse(json);
    }

    /// <summary>
    /// 记录管理员在系统中的敏感操作审计日志。
    /// 写入 XyAuditEvent 表，供合规审计查看。
    /// </summary>
    /// <param name="action">操作标识，如 "ConsentTemplateVersioned"、"DataLockCreated"</param>
    /// <param name="participantId">关联的被试 Id（可选）</param>
    /// <param name="projectId">关联的项目 Id（可选）</param>
    /// <param name="summary">操作摘要文字描述</param>
    /// <param name="payload">附加的 JSON 载荷对象，会被序列化存储</param>
    /// <remarks>
    /// 📘 async/await 模式：
    /// 这里返回 Task 而不是 async Task，是因为方法体中没有使用 await 前后的代码，
    /// 可以直接将 InsertAsync 返回的 Task 返回给调用方，节省编译器生成的状态机开销。
    /// </remarks>
    private Task WriteAdminAudit(string action, long? participantId, long? projectId, string summary, object payload = null)
    {
        return _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participantId,
            ProjectId = projectId,
            Action = action,
            Summary = summary,
            PayloadJson = payload == null ? null : JsonSerializer.Serialize(payload),
            EventTime = DateTime.Now
        });
    }
}
