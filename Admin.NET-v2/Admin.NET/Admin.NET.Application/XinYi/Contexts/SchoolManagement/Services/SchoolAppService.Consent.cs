using System.ComponentModel;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Mapster;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// SchoolAppService — 知情同意模板与监护人授权分部。
/// 负责管理伦理知情同意书的模板版本、以及线下回收的家长知情授权记录。
/// </summary>
/// <remarks>
/// 📋 伦理合规：
/// 根据《涉及人的生物医学研究伦理审查办法》，所有参与研究的未成年人必须获得
/// 其监护人签署的知情同意书。本模块管理同意书模板的版本迭代和签署记录，
/// 并在学生端正式入组前进行知情同意的状态约束（详见 XyConsentGating 纯函数）。
/// </remarks>
public partial class SchoolAppService
{
    /// <summary>
    /// 分页获取知情同意模板列表。
    /// 展示模板标题、版本号和正文摘要（取前 200 字符），减少大文本传输。
    /// </summary>
    [HttpPost("consent-template/page"), DisplayName("心忆轻训知情同意模板分页")]
    public async Task<SqlSugarPagedList<XyAdminConsentTemplateOutput>> ConsentTemplatePage(XyPageInput input)
    {
        var page = await _consentTemplateRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Title.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminConsentTemplateOutput
            {
                Id = u.Id,
                Title = u.Title,
                Version = u.Version,
                ContentSummary = u.Content,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 在内存对当页结果截断摘要，避免 SqlSugar 三元 Substring+拼接 在 SQLite/多库方言下生成非法 SQL
        foreach (var item in page.Items)
        {
            if (!string.IsNullOrEmpty(item.ContentSummary) && item.ContentSummary.Length > 200)
                item.ContentSummary = item.ContentSummary[..200] + "...";
        }
        return page;
    }

    /// <summary>
    /// 获取知情同意模板详情（含完整正文内容）。
    /// </summary>
    [HttpGet("consent-template/{id:long}"), DisplayName("心忆轻训知情同意模板详情")]
    public async Task<XyConsentTemplateDetailOutput> ConsentTemplateDetail(long id)
    {
        return await _consentTemplateRep.AsQueryable()
            .Where(item => item.Id == id)
            .Select(item => new XyConsentTemplateDetailOutput
            {
                Id = item.Id,
                Title = item.Title,
                Version = item.Version,
                Content = item.Content,
                IsEnabled = item.IsEnabled,
                CreateTime = item.CreateTime
            })
            .FirstAsync() ?? throw Oops.Oh("知情同意模板不存在");
    }

    /// <summary>
    /// 保存或更新科研知情同意书模板（含版本管理逻辑）。
    /// 如果正文或标题发生变化，会先将旧模板归档（禁用），再递增版本号创建新版本。
    /// 这一策略确保已签署的同意书始终指向签署时的模板版本，满足伦理审查的可追溯要求。
    /// </summary>
    /// <param name="input">知情同意模板实体，Id=0 时新增，Id>0 时更新</param>
    /// <returns>保存后的模板主键 Id</returns>
    [HttpPost("consent-template"), DisplayName("心忆轻训保存知情同意模板")]
    [UnitOfWork]
    public async Task<long> SaveConsentTemplate(XyConsentTemplateInput input)
    {
        // 必填字段校验
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Content))
            throw Oops.Oh("模板标题和内容不能为空");

        if (input.Id > 0)
        {
            // 版本追溯：编辑已有模板时，如果正文或标题发生变化，先归档旧模板再插入新版本
            var existing = await _consentTemplateRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("知情同意模板不存在");
            var contentChanged = existing.Title != input.Title || existing.Content != input.Content;

            if (contentChanged)
            {
                // 归档旧版本：禁用当前版本但保留记录，已签署的 consent_record 仍指向旧 TemplateId 和 TemplateVersion
                // 🔒 这是伦理合规的关键：已签署的同意书不能因为模板变更而失效
                existing.IsEnabled = false;
                await _consentTemplateRep.AsUpdateable(existing).UpdateColumns(u => u.IsEnabled).ExecuteCommandAsync();

                // 插入新版本，版本号自动递增（如 v1.0 → v1.1）
                var newVersion = AutoIncrementVersion(existing.Version);
                var newEntity = await _consentTemplateRep.AsInsertable(new XyConsentTemplate
                {
                    Title = input.Title,
                    Version = newVersion,
                    Content = input.Content,
                    IsEnabled = input.IsEnabled
                }).ExecuteReturnEntityAsync();

                await WriteAdminAudit("ConsentTemplateVersioned", null, null,
                    $"知情同意模板版本更新：旧版本 {existing.Version}(Id={existing.Id}) 已归档，新版本 {newVersion}(Id={newEntity.Id}) 已启用");
                return newEntity.Id;
            }

            // 内容未变，仅更新元数据（如启用状态、备注等）
            existing.IsEnabled = input.IsEnabled;
            await _consentTemplateRep.AsUpdateable(existing).UpdateColumns(u => u.IsEnabled).ExecuteCommandAsync();
            return input.Id;
        }

        // 新增模板：录入伦理委员会审核通过的新版本
        var createdEntity = await _consentTemplateRep.AsInsertable(new XyConsentTemplate
        {
            Title = input.Title,
            Version = string.IsNullOrWhiteSpace(input.Version) ? "v1.0" : input.Version,
            Content = input.Content,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        return createdEntity.Id;
    }

    /// <summary>
    /// 更新知情同意模板。
    /// 正文变更仍走版本化归档逻辑（委托给 SaveConsentTemplate），不是单纯的字段覆盖。
    /// </summary>
    [HttpPut("consent-template"), DisplayName("心忆轻训更新知情同意模板")]
    public Task<long> UpdateConsentTemplate(XyConsentTemplateInput input) => SaveConsentTemplate(input);

    /// <summary>
    /// 删除未被签署引用的知情同意模板。
    /// 已有签署记录时为了保护伦理证据完整性，不允许物理删除，只能停用或创建新版本。
    /// </summary>
    [HttpDelete("consent-template/{id:long}"), DisplayName("心忆轻训删除知情同意模板")]
    public async Task DeleteConsentTemplate(long id)
    {
        var entity = await _consentTemplateRep.GetByIdAsync(id) ?? throw Oops.Oh("知情同意模板不存在");
        
        // 🔒 保护检查：如果已有签署记录，不允许删除（伦理证据不可销毁）
        if (await _consentRecordRep.IsAnyAsync(u => u.TemplateId == id))
            throw Oops.Oh("模板已有签署记录，请停用或创建新版本");

        await _consentTemplateRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 自动递增版本号工具方法。
    /// 规则：v{major}.{minor + 1}，如 v1.0 → v1.1，v2.3 → v2.4。
    /// 不修改主版本号（major），因为主版本需要伦理委员会重新审批。
    /// </summary>
    /// <param name="currentVersion">当前版本号，如 "v1.0"</param>
    /// <returns>递增后的版本号，如 "v1.1"</returns>
    private static string AutoIncrementVersion(string currentVersion)
    {
        if (string.IsNullOrWhiteSpace(currentVersion)) return "v1.1";
        
        // 📘 C# 字符串操作：
        // TrimStart('v', 'V')：去除版本号前缀 'v' 或 'V'
        // Split('.')：按小数点分割为 major 和 minor 部分
        var parts = currentVersion.TrimStart('v', 'V').Split('.');
        if (parts.Length >= 2 && int.TryParse(parts[0], out var major) && int.TryParse(parts[1], out var minor))
            return $"v{major}.{minor + 1}";
        
        // 如果版本号格式不符合预期，在末尾追加 ".1" 作为后备
        return $"{currentVersion}.1";
    }

    /// <summary>
    /// 分页获取监护人知情授权记录（家长签字授权书）。
    /// 家长姓名会进行脱敏处理（如"王*明"），符合个人信息保护要求。
    /// </summary>
    [HttpPost("guardian-consent/page"), DisplayName("心忆轻训家长授权分页")]
    public async Task<SqlSugarPagedList<XyAdminGuardianConsentOutput>> GuardianConsentPage(XyPageInput input)
    {
        // 使用 LEFT JOIN 关联被试表，获取被试编号信息
        var page = await _guardianConsentRep.AsQueryable()
            .LeftJoin<XyParticipant>((u, p) => u.ParticipantId == p.Id)
            .WhereIF(input.ParticipantId.HasValue, u => u.ParticipantId == input.ParticipantId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.GuardianName.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select((u, p) => new XyAdminGuardianConsentOutput
            {
                Id = u.Id,
                ParticipantId = u.ParticipantId,
                ParticipantNo = p.ParticipantNo,
                GuardianName = u.GuardianName,
                FileId = u.FileId,
                Status = u.Status,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 强制对家长真实姓名遮罩脱敏，防止管理界面泄漏家长隐私
        foreach (var item in page.Items)
            item.GuardianName = XyDataMasker.MaskName(item.GuardianName);
        return page;
    }

    /// <summary>
    /// 获取家长授权记录详情。
    /// </summary>
    [HttpGet("guardian-consent/{id:long}"), DisplayName("心忆轻训家长授权详情")]
    public async Task<XyGuardianConsentDetailOutput> GuardianConsentDetail(long id)
    {
        return await _guardianConsentRep.AsQueryable()
            .Where(item => item.Id == id)
            .Select(item => new XyGuardianConsentDetailOutput
            {
                Id = item.Id,
                ParticipantId = item.ParticipantId,
                GuardianName = item.GuardianName,
                FileId = item.FileId,
                Status = item.Status
            })
            .FirstAsync() ?? throw Oops.Oh("家长授权记录不存在");
    }

    /// <summary>
    /// 录入或覆盖线下回收的家长签字授权单。
    /// 如果被试已成年（非未成年人），则 GuardianPending 状态会自动转为 OfflineGuardianConfirmed。
    /// </summary>
    /// <remarks>
    /// 🧪 成年被试的特殊处理：
    /// 年满 18 周岁的被试在法律上具有完全民事行为能力，本人签署即有效，
    /// 不再需要家长另行授权。因此 GuardianPending 状态自动跳转为确认。
    /// </remarks>
    [HttpPost("guardian-consent"), DisplayName("心忆轻训保存家长授权")]
    [UnitOfWork]
    public async Task<long> SaveGuardianConsent(XyGuardianConsentInput input)
    {
        // 基本校验
        if (input.ParticipantId <= 0) throw Oops.Oh("被试不能为空");
        if (string.IsNullOrWhiteSpace(input.GuardianName)) throw Oops.Oh("监护人姓名不能为空");
        
        var participant = await _participantRep.GetByIdAsync(input.ParticipantId) ?? throw Oops.Oh("被试不存在");
        
        // 成年被试无需等待家长授权，跳过 GuardianPending 状态
        var status = !participant.IsMinor && input.Status == XyConsentStatusEnum.GuardianPending
            ? XyConsentStatusEnum.OfflineGuardianConfirmed
            : input.Status;

        long consentId;
        if (input.Id > 0)
        {
            // 更新已有授权记录：校验被试匹配，防止误操作
            var existing = await _guardianConsentRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("家长授权记录不存在");
            if (existing.ParticipantId != input.ParticipantId)
                throw Oops.Oh("家长授权记录与被试不匹配");
            existing.GuardianName = input.GuardianName;
            existing.FileId = input.FileId;
            existing.Status = status;
            await _guardianConsentRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.GuardianName, u.FileId, u.Status })
                .ExecuteCommandAsync();
            consentId = existing.Id;
        }
        else
        {
            // 新增授权记录
            var newEntity = await _guardianConsentRep.AsInsertable(new XyGuardianConsent
            {
                ParticipantId = input.ParticipantId,
                GuardianName = input.GuardianName,
                FileId = input.FileId,
                Status = status
            }).ExecuteReturnEntityAsync();
            consentId = newEntity.Id;
        }

        // 同步更新被试的监护人授权状态和入组状态
        // 如果知情同意+家长授权都通过，被试状态从 PendingConsent 转为已入组
        await SyncGuardianConsentStatus(participant, status);
        return consentId;
    }

    /// <summary>
    /// 更新家长授权（委托给 SaveGuardianConsent）。
    /// </summary>
    [HttpPut("guardian-consent"), DisplayName("心忆轻训更新家长授权")]
    public Task<long> UpdateGuardianConsent(XyGuardianConsentInput input) => SaveGuardianConsent(input);

    /// <summary>
    /// 删除家长授权记录。
    /// 已确认（Signed/Confirmed）的授权记录是合规证据，不允许删除，
    /// 只能选择撤回或补充新记录。
    /// </summary>
    [HttpDelete("guardian-consent/{id:long}"), DisplayName("心忆轻训删除家长授权")]
    public async Task DeleteGuardianConsent(long id)
    {
        var entity = await _guardianConsentRep.GetByIdAsync(id) ?? throw Oops.Oh("家长授权记录不存在");
        
        // 🔒 合规保护：已确认的授权记录不可删除
        if (entity.Status is XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed)
            throw Oops.Oh("已确认的家长授权属于合规证据，请改为撤回或补充新记录");

        await _guardianConsentRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 同步更新被试的监护人授权状态和入组状态。
    /// 当监护人授权状态变更时，检查知情同意+家长授权是否都已通过，
    /// 如果均为通过状态，则推动被试状态从 PendingConsent 进入已入组状态。
    /// </summary>
    /// <param name="participant">被试实体</param>
    /// <param name="guardianStatus">监护人授权的新状态</param>
    /// <remarks>
    /// 📘 状态机的使用：
    /// XyConsentGating.IsConsentPassed 是纯函数，判定知情同意是否已全部满足；
    /// XyParticipantStateMachine.OnConsentSigned 是状态机转换函数，
    /// 根据当前状态和触发事件计算下一个状态。
    /// 这两者都位于 Domain/ 目录，是可单元测试的纯函数。
    /// </remarks>
    private async Task SyncGuardianConsentStatus(XyParticipant participant, XyConsentStatusEnum guardianStatus)
    {
        participant.GuardianConsentStatus = guardianStatus;
        
        // 如果当前处于"待知情同意"状态，且知情同意+家长授权都已通过，
        // 则推动状态机进入已入组状态
        if (participant.Status == XyParticipantStatusEnum.PendingConsent
            && XyConsentGating.IsConsentPassed(participant.ConsentStatus, guardianStatus, participant.IsMinor))
        {
            participant.Status = XyParticipantStateMachine.OnConsentSigned(participant.Status);
        }

        // 只更新 GuardianceConsentStatus 和 Status 两个字段
        await _participantRep.AsUpdateable(participant)
            .UpdateColumns(u => new { u.GuardianConsentStatus, u.Status })
            .ExecuteCommandAsync();
    }

    // ConsentTemplatePage 的 /// <summary> 已在上面实现
}
