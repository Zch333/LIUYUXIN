using System.ComponentModel;
using System.Text.Json;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Mapster;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 科研端服务（ResearchAppService）—— 心忆轻训科研数据管理门面。
/// 按业务能力拆分为多个 partial 文件：Project / Rct / Data / Export / Hrv。
/// </summary>
/// <remarks>
/// 🧪 业务职责：
/// - 研究项目管理（CRUD + 归档）
/// - 项目成员授权管理
/// - RCT 分组配置与随机化
/// - 科研数据检索（被试、Session、Trial、量表答卷）
/// - 数据完整率评估与锁库
/// - 科研导出申请与受控下载
/// - HRV 生理数据录入
/// 
/// 🔐 权限模型：
/// - Research（科研人员）：可查看脱敏数据
/// - ResearchManager（科研管理员）：可管理项目、锁库、HRV 录入等
/// - 系统管理员/PI/Owner：具有查看原始数据的特权（CanViewRawResearchData）
/// 
/// 数据脱敏策略：
/// 非特权用户查看的数据会自动进行"去标识化双盲脱敏"：
/// 1. 被试编号遮蔽（XyDataMasker.MaskCode）
/// 2. RCT 分组信息隐藏
/// 3. Stimulus 内容和按键记录擦除
/// 4. JSON 载荷摘要化处理
/// 
/// 📘 partial class：
/// 主类承载仓储字段、构造函数、跨能力共享的数据范围守卫与审计方法。
/// 端点分散在各分部的 partial 文件中：
/// - ResearchAppService.Project.cs：项目与成员 CRUD
/// - ResearchAppService.Rct.cs：RCT 组别与随机化
/// - ResearchAppService.Data.cs：被试/Session/Trial/量表/锁库
/// - ResearchAppService.Export.cs：科研导出
/// - ResearchAppService.Hrv.cs：HRV 手工录入
/// </remarks>
[ApiDescriptionSettings("心忆轻训科研端", Name = "XyResearch", Order = 103)]
[Route("api/xinyi/research")]
[Authorize]
public partial class ResearchAppService : IDynamicApiController, ITransient
{
    /// <summary>项目实体仓储</summary>
    private readonly SqlSugarRepository<XyProject> _projectRep;
    /// <summary>项目成员授权关联表仓储</summary>
    private readonly SqlSugarRepository<XyProjectMember> _projectMemberRep;
    /// <summary>系统用户表仓储</summary>
    private readonly SqlSugarRepository<SysUser> _sysUserRep;
    /// <summary>被试档案仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>RCT 实验组别定义仓储</summary>
    private readonly SqlSugarRepository<XyRctGroup> _groupRep;
    /// <summary>随机分组日志记录仓储</summary>
    private readonly SqlSugarRepository<XyRandomizationRecord> _randomRep;
    /// <summary>训练会话记录仓储</summary>
    private readonly SqlSugarRepository<XyTrainingSession> _sessionRep;
    /// <summary>训练 Trial 流水日志仓储</summary>
    private readonly SqlSugarRepository<XyTrainingTrial> _trialRep;
    /// <summary>量表答卷仓储</summary>
    private readonly SqlSugarRepository<XyScaleResponse> _scaleResponseRep;
    /// <summary>量表答案明细仓储</summary>
    private readonly SqlSugarRepository<XyScaleAnswer> _scaleAnswerRep;
    /// <summary>数据锁库记录仓储</summary>
    private readonly SqlSugarRepository<XyDataLock> _lockRep;
    /// <summary>数据导出申请工作单仓储</summary>
    private readonly SqlSugarRepository<XyExportJob> _exportRep;
    /// <summary>导出下载审计日志仓储</summary>
    private readonly SqlSugarRepository<XyExportDownloadLog> _downloadLogRep;
    /// <summary>审计日志仓储</summary>
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;
    /// <summary>HRV 生理记录仓储</summary>
    private readonly SqlSugarRepository<XyHrvRecord> _hrvRep;
    /// <summary>知情同意模板仓储（HRV 附加同意校验使用）</summary>
    private readonly SqlSugarRepository<XyConsentTemplate> _consentTemplateRep;
    /// <summary>知情同意签署记录仓储</summary>
    private readonly SqlSugarRepository<XyConsentRecord> _consentRecordRep;
    /// <summary>权限守卫安全组件，提供用户角色和访问控制判定</summary>
    private readonly XyAccessGuard _accessGuard;
    /// <summary>DI 作用域工厂：下载审计终态在 Action 返回后由追踪流独立作用域回写（P0-2）</summary>
    private readonly IServiceScopeFactory _scopeFactory;
    /// <summary>日志组件</summary>
    private readonly ILogger<ResearchAppService> _logger;

    /// <summary>
    /// 构造函数 —— 装配各项仓储与守卫依赖，由 Furion DI 注入。
    /// </summary>
    public ResearchAppService(
        SqlSugarRepository<XyProject> projectRep,
        SqlSugarRepository<XyProjectMember> projectMemberRep,
        SqlSugarRepository<SysUser> sysUserRep,
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyRctGroup> groupRep,
        SqlSugarRepository<XyRandomizationRecord> randomRep,
        SqlSugarRepository<XyTrainingSession> sessionRep,
        SqlSugarRepository<XyTrainingTrial> trialRep,
        SqlSugarRepository<XyScaleResponse> scaleResponseRep,
        SqlSugarRepository<XyScaleAnswer> scaleAnswerRep,
        SqlSugarRepository<XyDataLock> lockRep,
        SqlSugarRepository<XyExportJob> exportRep,
        SqlSugarRepository<XyExportDownloadLog> downloadLogRep,
        SqlSugarRepository<XyAuditEvent> auditRep,
        SqlSugarRepository<XyHrvRecord> hrvRep,
        SqlSugarRepository<XyConsentTemplate> consentTemplateRep,
        SqlSugarRepository<XyConsentRecord> consentRecordRep,
        XyAccessGuard accessGuard,
        IServiceScopeFactory scopeFactory,
        ILogger<ResearchAppService> logger)
    {
        _projectRep = projectRep;
        _projectMemberRep = projectMemberRep;
        _sysUserRep = sysUserRep;
        _participantRep = participantRep;
        _groupRep = groupRep;
        _randomRep = randomRep;
        _sessionRep = sessionRep;
        _trialRep = trialRep;
        _scaleResponseRep = scaleResponseRep;
        _scaleAnswerRep = scaleAnswerRep;
        _lockRep = lockRep;
        _exportRep = exportRep;
        _downloadLogRep = downloadLogRep;
        _auditRep = auditRep;
        _hrvRep = hrvRep;
        _consentTemplateRep = consentTemplateRep;
        _consentRecordRep = consentRecordRep;
        _accessGuard = accessGuard;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    // ---- 以下为跨能力共享方法 ----

    /// <summary>
    /// 获取当前操作者在项目成员表中已获授权操作的项目主键 Id 数组。
    /// 超级系统管理员直接返回 null 以豁免过滤（即不过滤项目）。
    /// </summary>
    /// <returns>有权限的项目 Id 列表，null 表示全部项目</returns>
    private async Task<List<long>?> GetAuthorizedProjectIds()
    {
        // 系统管理员可查看所有项目
        if (await _accessGuard.HasAnyRole([XyResearchAccessPolicy.SystemAdminRoleCode])) return null;

        // 查询用户在项目成员表中的授权记录
        var memberProjectIds = await _projectMemberRep.AsQueryable()
            .Where(u => u.UserId == _accessGuard.UserId)
            .Select(u => u.ProjectId)
            .ToListAsync();

        // 查询用户作为 PI 的项目
        var piProjectIds = await _projectRep.AsQueryable()
            .Where(u => u.PiUserId == _accessGuard.UserId)
            .Select(u => u.Id)
            .ToListAsync();

        // 并集去重：用户可能是某些项目的成员，同时又是另一些项目的 PI
        return memberProjectIds.Concat(piProjectIds).Distinct().ToList();
    }

    /// <summary>
    /// 项目级权限校验，如果当前用户对指定项目无权限，则抛出异常阻断。
    /// </summary>
    /// <param name="projectId">待校验的项目 Id</param>
    /// <exception cref="Furion.FriendlyException.FriendlyException">无权限时抛出</exception>
    private async Task EnsureResearchProjectAccess(long projectId)
    {
        var projectIds = await GetAuthorizedProjectIds();
        if (projectIds != null && !projectIds.Contains(projectId))
            throw Oops.Oh("无该研究项目数据访问权限");
    }

    /// <summary>
    /// 检测项目是否已被锁库（只读归档），若锁库则抛出异常。
    /// 用于保护已锁库项目的数据不被修改。
    /// </summary>
    /// <param name="projectId">待校验的项目 Id</param>
    private async Task EnsureProjectWritable(long projectId)
    {
        // 查询该项目是否有已锁定的锁库记录
        var hasActiveLock = await _lockRep.IsAnyAsync(u => u.ProjectId == projectId && u.IsLocked);
        
        // 使用纯函数 XyDataLockGuard.DecideWriteAccess 判定是否可写
        // 📘 纯函数模式：判定逻辑在 Domain/ 中，可单元测试
        var decision = XyDataLockGuard.DecideWriteAccess(
            hasActiveLock,
            "科研端原始分组、被试状态或研究数据不可修改",
            "项目已锁库，原始分组和研究数据不可修改");

        if (!decision.IsWriteForbidden) return;

        // 审计日志记录尝试写锁库项目的操作
        await WriteAudit(decision.AuditAction, projectId, decision.AuditSummary);
        throw Oops.Oh(decision.ErrorMessage);
    }

    /// <summary>
    /// 判断当前用户是否有查看原始（未脱敏）科研数据的特权。
    /// 特权用户包括：超级系统管理员、项目 PI、项目发起人等。
    /// </summary>
    private Task<bool> CanViewRawResearchData()
    {
        return _accessGuard.HasAnyRole(XyResearchAccessPolicy.RawResearchDataRoleCodes);
    }

    /// <summary>
    /// 插入一条科研审计事件流水记录。
    /// </summary>
    /// <param name="action">操作类型标识</param>
    /// <param name="projectId">关联项目 Id</param>
    /// <param name="summary">操作描述</param>
    /// <param name="participantId">关联被试 Id（可选）</param>
    private Task WriteAudit(string action, long? projectId, string summary, long? participantId = null)
    {
        return _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _accessGuard.UserId,
            ParticipantId = participantId,
            ProjectId = projectId,
            Action = action,
            Summary = summary,
            EventTime = DateTime.Now
        });
    }
}
