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
    // WEB 手工填入优先的生理数据通道：RR 序列驱动后端纯函数复算指标，指标直录仅为应急兜底（设备直连为远期 P3）。
    public async Task<long> EnterHrvManually(XyHrvManualInput input)
    {
        // 先取被试定位所属项目再做范围校验：项目级访问控制是生理数据写入的唯一入口闸门，被试必须真实存在。
        var participant = await _participantRep.GetByIdAsync(input.ParticipantId)
            ?? throw Oops.Oh("被试不存在");
        // 数据范围守卫：仅项目授权成员可录入生理数据。
        await EnsureResearchProjectAccess(participant.ProjectId);
        // 锁库守卫：xy_data_lock 锁定后原始生理数据冻结，写路径一律经此拦截。
        await EnsureProjectWritable(participant.ProjectId);
        // 合规前置：HRV 附加知情同意未落实即拒收，避免产生无伦理授权的敏感生理数据。
        await EnsureHrvConsent(participant);

        // 服务端补全归属与溯源字段：被试/项目/会话/采集阶段与操作人，入口参数只决定业务值。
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

        // 采集阶段收敛为封闭枚举（rest/training），拒绝自由文本混入，保证后续分析口径一致。
        if (entity.Phase is not ("rest" or "training"))
            throw Oops.Oh("采集阶段仅支持 rest 或 training");

        // RR 序列优先通道：解析与复算均为无副作用纯函数，同输入同输出，便于质控复核与审计回放。
        if (!string.IsNullOrWhiteSpace(input.RrText))
        {
            var rr = XyHrvMetrics.ParseRrText(input.RrText);
            var m = XyHrvMetrics.Compute(rr);
            // 样本量下限守卫：低于最小样本数的 HRV 指标缺乏统计效力，直接拒收而非入库低质量数据。
            if (m.AcceptedCount < XyHrvMetrics.MinSampleCount)
                throw Oops.Oh($"有效 RR 间期样本过少（{m.AcceptedCount}<{XyHrvMetrics.MinSampleCount}），请检查录入数据。");

            // 原始 RR 序列落库存档保留复算与追溯能力，时域指标冗余入库便于报表与导出直接读取。
            entity.RrIntervalsJson = JsonSerializer.Serialize(rr);
            entity.MeanHr = (decimal)m.MeanHr;
            entity.Sdnn = (decimal)m.Sdnn;
            entity.Rmssd = (decimal)m.Rmssd;
            entity.Pnn50 = (decimal)m.Pnn50;
            entity.ArtifactRatio = (decimal)m.ArtifactRatio;
            entity.SampleCount = m.AcceptedCount;
            entity.CaptureSource = "manual_rr";
        }
        // 应急通道：四项时域指标必须全部填写才放行，防止半套指标入库后被误用于分析；此通道无 RR 序列可复算。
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

        // 落库即留痕：审计文案携带录入通道与脱敏后的被试编号，原始标识不进审计日志。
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
    // 分页只暴露时域指标与被试编号，原始 RR 序列不随列表返回，控制敏感生理数据的扩散面。
    public async Task<SqlSugarPagedList<XyHrvRecordOutput>> HrvPage(XyPageInput input)
    {
        var projectIds = await GetAuthorizedProjectIds();
        // 按角色判定原始数据阅览特权：无特权用户只获脱敏编号，IsMasked 标记随记录一并返回。
        var canViewRaw = await CanViewRawResearchData();

        // 列表查询即做数据范围收敛：仅返回当前用户在成员授权范围内的项目数据。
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

        // 输出层二次脱敏：无特权时对被试编号做掩码替换，特权用户保留原始编号便于科研复核。
        if (!canViewRaw)
        {
            foreach (var item in page.Items)
            {
                item.ParticipantNo = XyDataMasker.MaskCode(item.ParticipantNo);
                item.IsMasked = true;
            }
        }

        // 读取留痕：记录分页参数与是否脱敏，为数据访问审计提供完整证据链。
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
        // 主知情同意是生理数据采集的伦理底线：仅已签署或监护人线下确认的被试可通过。
        if (participant.ConsentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            throw Oops.Oh("该被试未完成主知情同意，不能录入 HRV 生理数据。");

        // 检索启用的 HRV 附加知情模板；模板体系缺失时由主知情覆盖放行（试点兼容，避免阻塞存量项目）。
        var hrvTemplates = await _consentTemplateRep.AsQueryable()
            .Where(u => u.IsEnabled && (u.Title.Contains("HRV") || u.Title.Contains("心率变异") || u.Title.Contains("生理")))
            .Select(u => u.Id)
            .ToListAsync();
        if (hrvTemplates.Count == 0) return;

        // 附加同意以"任一 HRV 模板已签署"为通过标准，与主知情构成双层合规闸门。
        var signed = await _consentRecordRep.AsQueryable()
            .Where(u =>
                u.ParticipantId == participant.Id
                && hrvTemplates.Contains(u.TemplateId)
                && (u.Status == XyConsentStatusEnum.Signed || u.Status == XyConsentStatusEnum.OfflineGuardianConfirmed))
            .AnyAsync();
        // 模板既在即视为项目要求：存在 HRV 模板但未签署时严格拒绝，不可绕过附加同意。
        if (!signed)
            throw Oops.Oh("该被试未签署 HRV 附加知情同意，不能录入生理数据。");
    }
}
