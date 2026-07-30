using System.ComponentModel;
using System.Text.Json;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// ResearchAppService — HRV 手工录入分部（V1.1 G2 / BLUE.MD 10A）。
/// WEB 手工填入优先：RR 序列后端纯函数复算，或仅指标应急录入；锁库后禁止新增。
/// </summary>
public partial class ResearchAppService
{
    /// <summary>
    /// HRV 手工录入。RrText 优先→Domain 纯函数复算；否则走四项指标应急通道。
    /// </summary>
    [HttpPost("hrv/manual-entry"), DisplayName("心忆轻训HRV手工录入")]
    [XyAuthorize(XyRole.ResearchManager)]
    public async Task<long> EnterHrvManually(XyHrvManualInput input)
    {
        var participant = await _participantRep.GetByIdAsync(input.ParticipantId)
            ?? throw Oops.Oh("被试不存在");
        await EnsureResearchProjectAccess(participant.ProjectId);
        await EnsureProjectWritable(participant.ProjectId);
        await EnsureHrvConsent(participant);

        var entity = new XyHrvRecord
        {
            ParticipantId = participant.Id,
            ProjectId = participant.ProjectId,
            SessionId = input.SessionId,
            Phase = string.IsNullOrWhiteSpace(input.Phase) ? "rest" : input.Phase.Trim().ToLowerInvariant(),
            DeviceModel = input.DeviceModel?.Trim(),
            Note = input.Note?.Trim(),
            CaptureTime = DateTime.Now,
            CreateTime = DateTime.Now,
            EnteredByUserId = _accessGuard.UserId
        };

        if (entity.Phase is not ("rest" or "training"))
            throw Oops.Oh("采集阶段仅支持 rest 或 training");

        if (!string.IsNullOrWhiteSpace(input.RrText))
        {
            var rr = XyHrvMetrics.ParseRrText(input.RrText);
            var m = XyHrvMetrics.Compute(rr);
            if (m.AcceptedCount < XyHrvMetrics.MinSampleCount)
                throw Oops.Oh($"有效 RR 间期样本过少（{m.AcceptedCount}<{XyHrvMetrics.MinSampleCount}），请检查录入数据。");

            entity.RrIntervalsJson = JsonSerializer.Serialize(rr);
            entity.MeanHr = (decimal)m.MeanHr;
            entity.Sdnn = (decimal)m.Sdnn;
            entity.Rmssd = (decimal)m.Rmssd;
            entity.Pnn50 = (decimal)m.Pnn50;
            entity.ArtifactRatio = (decimal)m.ArtifactRatio;
            entity.SampleCount = m.AcceptedCount;
            entity.CaptureSource = "manual_rr";
        }
        else
        {
            if (input.MeanHr is null || input.Sdnn is null || input.Rmssd is null || input.Pnn50 is null)
                throw Oops.Oh("未提供 RR 序列时，MeanHR/SDNN/RMSSD/pNN50 必须全部填写。");
            entity.MeanHr = input.MeanHr.Value;
            entity.Sdnn = input.Sdnn.Value;
            entity.Rmssd = input.Rmssd.Value;
            entity.Pnn50 = input.Pnn50.Value;
            entity.ArtifactRatio = null;
            entity.SampleCount = 0;
            entity.CaptureSource = "manual_metric";
        }

        var saved = await _hrvRep.AsInsertable(entity).ExecuteReturnEntityAsync();
        await WriteAudit(
            "HrvRecordEntered",
            participant.ProjectId,
            $"HRV 手工录入（{entity.CaptureSource}），被试 {XyDataMasker.MaskCode(participant.ParticipantNo)}",
            participant.Id);
        return saved.Id;
    }

    /// <summary>
    /// HRV 记录分页。仅暴露被试编号与时域指标；原始 RR 不随列表返回。
    /// </summary>
    [HttpPost("hrv/page"), DisplayName("心忆轻训HRV记录分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyHrvRecordOutput>> HrvPage(XyPageInput input)
    {
        var projectIds = await GetAuthorizedProjectIds();
        var canViewRaw = await CanViewRawResearchData();

        var page = await _hrvRep.AsQueryable()
            .LeftJoin<XyParticipant>((h, p) => h.ParticipantId == p.Id)
            .WhereIF(projectIds != null, (h, p) => projectIds.Contains(h.ProjectId))
            .WhereIF(input.ProjectId.HasValue, (h, p) => h.ProjectId == input.ProjectId)
            .WhereIF(input.ParticipantId.HasValue, (h, p) => h.ParticipantId == input.ParticipantId)
            .OrderByDescending((h, p) => h.CaptureTime)
            .Select((h, p) => new XyHrvRecordOutput
            {
                Id = h.Id,
                ProjectId = h.ProjectId,
                ParticipantNo = p.ParticipantNo,
                Phase = h.Phase,
                MeanHr = h.MeanHr,
                Sdnn = h.Sdnn,
                Rmssd = h.Rmssd,
                Pnn50 = h.Pnn50,
                ArtifactRatio = h.ArtifactRatio,
                SampleCount = h.SampleCount,
                CaptureSource = h.CaptureSource,
                CaptureTime = h.CaptureTime,
                IsMasked = true
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
                item.IsMasked = true;
            }
        }

        await WriteAudit(
            "HrvRecordRead",
            input.ProjectId,
            $"科研HRV分页：Page={input.Page}, PageSize={input.PageSize}, Masked={!canViewRaw}");
        return page;
    }

    /// <summary>
    /// HRV 附加知情同意：
    /// 1) 主知情必须已签；
    /// 2) 若存在标题含 HRV 的启用模板，则须签署对应模板；否则主同意覆盖（试点兼容，避免阻塞）。
    /// </summary>
    private async Task EnsureHrvConsent(XyParticipant participant)
    {
        if (participant.ConsentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            throw Oops.Oh("该被试未完成主知情同意，不能录入 HRV 生理数据。");

        var hrvTemplates = await _consentTemplateRep.AsQueryable()
            .Where(u => u.IsEnabled && (u.Title.Contains("HRV") || u.Title.Contains("心率变异") || u.Title.Contains("生理")))
            .Select(u => u.Id)
            .ToListAsync();
        if (hrvTemplates.Count == 0) return;

        var signed = await _consentRecordRep.AsQueryable()
            .Where(u =>
                u.ParticipantId == participant.Id
                && hrvTemplates.Contains(u.TemplateId)
                && (u.Status == XyConsentStatusEnum.Signed || u.Status == XyConsentStatusEnum.OfflineGuardianConfirmed))
            .AnyAsync();
        if (!signed)
            throw Oops.Oh("该被试未签署 HRV 附加知情同意，不能录入生理数据。");
    }
}
