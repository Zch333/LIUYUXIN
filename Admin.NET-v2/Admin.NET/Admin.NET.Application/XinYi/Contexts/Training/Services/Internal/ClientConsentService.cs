using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端知情同意协作服务。无 HTTP 路由；由 ClientAppService 门面委托。
/// </summary>
public sealed class ClientConsentService : ITransient
{
    private readonly ClientGateService _gate;
    private readonly SqlSugarRepository<XyConsentTemplate> _consentTemplateRep;
    private readonly SqlSugarRepository<XyConsentRecord> _consentRecordRep;
    private readonly SqlSugarRepository<XyParticipant> _participantRep;

    public ClientConsentService(
        ClientGateService gate,
        SqlSugarRepository<XyConsentTemplate> consentTemplateRep,
        SqlSugarRepository<XyConsentRecord> consentRecordRep,
        SqlSugarRepository<XyParticipant> participantRep)
    {
        _gate = gate;
        _consentTemplateRep = consentTemplateRep;
        _consentRecordRep = consentRecordRep;
        _participantRep = participantRep;
    }

    /// <summary>
    /// 获取系统当前启用的最新知情同意书文本模版。
    /// </summary>
    public async Task<XyClientConsentOutput> CurrentConsent()
    {
        // ClearFilter：模板为系统配置，不受学生 Self/CreateUserId 数据范围影响
        var templates = await _consentTemplateRep.AsQueryable()
            .ClearFilter()
            .Where(u => u.IsEnabled && u.IsDelete == false)
            .OrderByDescending(u => u.CreateTime)
            .Take(1)
            .ToListAsync();
        var template = templates.Count > 0 ? templates[0] : throw Oops.Oh("当前没有启用的知情同意模板");
        return new XyClientConsentOutput
        {
            TemplateId = template.Id,
            Title = template.Title,
            Version = template.Version,
            Content = template.Content,
            IsEnabled = template.IsEnabled,
            CreateTime = template.CreateTime,
            // 版本新鲜度提示：模板超过一年即提示复核伦理版本，避免用过期条款签署
            IsExpired = template.CreateTime < DateTime.Now.AddYears(-1),
            VersionWarning = template.CreateTime < DateTime.Now.AddYears(-1)
                ? "当前知情同意模板已超过一年，请联系项目管理员复核伦理版本后再签署。"
                : null
        };
    }

    /// <summary>
    /// 学生在线确认并签署知情同意书。
    /// 签署后状态将流转至待基线状态。
    /// </summary>
    public async Task SignConsent(XyConsentSignInput input)
    {
        // 显式确认门控：未勾选确认即 Fail Fast，不可进入训练流程
        if (!input.Confirmed) throw Oops.Oh("必须确认知情同意后才能进入训练流程");

        var participant = await _gate.RequireStudentAccess();
        if (participant.Status is XyParticipantStatusEnum.Frozen or XyParticipantStatusEnum.Withdrawn or XyParticipantStatusEnum.Lost or XyParticipantStatusEnum.Completed)
            throw Oops.Oh("当前账号已退出、冻结、失访或完成项目，无法重新签署知情同意");
        // P2：模板为共享配置，ClearFilter 后再按 Id 取
        var templates = await _consentTemplateRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == input.TemplateId && u.IsDelete == false)
            .Take(1)
            .ToListAsync();
        // 门控：模板不存在或未启用一律拒签，避免学生在无效条款上完成签署
        if (templates.Count == 0) throw Oops.Oh("知情同意模板不存在");
        var template = templates[0];
        if (!template.IsEnabled) throw Oops.Oh("知情同意模板未启用，请联系项目管理员确认当前版本");

        // 生成唯一的签署数字指纹凭证
        // 版本快照：签署时固化模板版本，形成知情同意的不可抵赖证据链
        await _consentRecordRep.InsertAsync(new XyConsentRecord
        {
            ParticipantId = participant.Id,
            TemplateId = template.Id,
            TemplateVersion = template.Version,
            SignatureHash = input.SignatureHash ?? XyHash.Sha256($"{participant.Id}:{template.Id}:{DateTime.Now:O}")
        });

        // 变更档案状态：仅当本人同意+未成年人监护授权均满足时，才推进至待基线（T0）阶段，与管理端 SyncGuardianConsentStatus 口径一致
        participant.ConsentStatus = XyConsentStatusEnum.Signed;
        if (participant.Status == XyParticipantStatusEnum.PendingConsent
            && XyConsentGating.IsConsentPassed(participant.ConsentStatus, participant.GuardianConsentStatus, participant.IsMinor))
        {
            participant.Status = XyParticipantStateMachine.OnConsentSigned(participant.Status);
        }
        await _participantRep.AsUpdateable(participant).UpdateColumns(u => new { u.ConsentStatus, u.Status }).ExecuteCommandAsync();
    }
}
