using System.ComponentModel;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// ResearchAppService — 科研导出能力分部：申请 / 分页 / 下载审计 / 受控下载。
/// </summary>
public partial class ResearchAppService
{
    /// <summary>
    /// 申请将项目下的数据集（如 12周RCT实验原始明细）进行导出。
    /// 系统在后台异步创建导出工作任务（Status = Pending），需由数据安全委员会在后台审核合规性。
    /// </summary>
    /// <param name="input">包含项目Id及导出理由</param>
    /// <returns>新导出的工作包任务状态与预计就绪时间</returns>
    [HttpPost("export/apply"), DisplayName("心忆轻训科研导出申请")]
    [XyAuthorize(XyRole.Research)]
    public async Task<object> ExportApply(XyExportApplyInput input)
    {
        await EnsureResearchProjectAccess(input.ProjectId);

        // 审阅报告 review-2 P0-1：科研申请数据集类型收敛为封闭枚举白名单，
        // PersonalData:* 等用途混淆字符串由服务端强制拒绝，不依赖审批者人工识别。
        if (!XyExportPurposeGuard.IsAllowedResearchDatasetType(input.DatasetType))
            throw Oops.Oh("不支持的数据集类型：科研导出仅允许封闭枚举内的去标识化数据集");

        var activeLock = await _lockRep.AsQueryable()
            .Where(u => u.ProjectId == input.ProjectId && u.IsLocked)
            .OrderByDescending(u => u.CreateTime)
            .FirstAsync();
        if (activeLock == null) throw Oops.Oh("科研导出必须先完成数据锁库");

        var newEntity = await _exportRep.AsInsertable(new XyExportJob
        {
            ProjectId = input.ProjectId,
            DatasetType = input.DatasetType,
            Purpose = XyExportPurpose.ResearchDeidentified,
            Origin = XyExportOrigin.ResearchApplication,
            ApplyReason = $"LockVersion={activeLock.LockVersion}; {input.ApplyReason}",
            Status = XyReviewStatusEnum.Pending
        }).ExecuteReturnEntityAsync();

        var id = newEntity.Id;
        await WriteAudit("ResearchExportApply", input.ProjectId, $"科研导出申请：DatasetType={input.DatasetType}, LockVersion={activeLock.LockVersion}");
        return new { jobId = id, jobStatus = "Pending", etaSeconds = 30 };
    }

    /// <summary>
    /// 科研端查看本人授权项目下的导出任务状态与生成结果。
    /// </summary>
    [HttpPost("export/page"), DisplayName("心忆轻训科研导出任务分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyComplianceExportJobOutput>> ExportPage(XyPageInput input)
    {
        var projectIds = await GetAuthorizedProjectIds();

        var page = await _exportRep.AsQueryable()
            // 审阅报告 review-2 P0-1：科研端仅可见科研用途任务；
            // 存量 PersonalData:* 任务（Purpose 字段尚未回填）同样强制排除。
            .Where(u => u.Purpose == XyExportPurpose.ResearchDeidentified &&
                !u.DatasetType.ToLower().StartsWith(XyExportPurposeGuard.LegacyPersonalDataPrefix))
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyComplianceExportJobOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                DatasetType = u.DatasetType,
                ApplyReason = u.ApplyReason,
                Status = u.Status,
                ExpireTime = u.ExpireTime,
                FileUrl = string.IsNullOrWhiteSpace(u.FileUrl) ? null : "ready",
                CreateTime = u.CreateTime,
                Purpose = u.Purpose,
                ReviewUserId = u.ReviewUserId,
                ReviewTime = u.ReviewTime,
                ReviewRemark = u.ReviewRemark
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 审阅报告 P1-5：可下载状态由服务端权威裁决（完成态 + 文件就绪 + 未过期），
        // 前端不再自行用状态码+文件字段拼凑（与 AssertExportDownloadable 语义保持一致）。
        var now = DateTime.Now;
        foreach (var item in page.Items)
            item.CanDownload = item.Status == XyReviewStatusEnum.Completed
                && !string.IsNullOrWhiteSpace(item.FileUrl)
                && (item.ExpireTime == null || item.ExpireTime > now);

        await WriteAudit("ResearchExportRead", input.ProjectId, string.Format("科研导出任务读取：Page={0}, PageSize={1}", input.Page, input.PageSize));
        return page;
    }

    /// <summary>
    /// 兼容保留旧路由，但禁止客户端直接写权威下载审计。
    /// 权威记录只允许由真实下载路径在文件验签解密成功后追加。
    /// </summary>
    [HttpPost("export/download-log"), DisplayName("心忆轻训科研导出下载审计（已停用）")]
    [XyAuthorize(XyRole.Research)]
    public Task RejectStandaloneDownloadLog()
        => throw Oops.Oh("下载审计由实际文件下载自动记录，请直接使用导出下载功能");

    /// <summary>
    /// 科研端受控下载导出文件。文件不走 wwwroot 静态目录，必须经过权限、状态和过期校验。
    /// 下载审计（谁/何时/何 IP 下载了哪份文件）在验签解密成功后写入，是唯一权威下载证据。
    /// </summary>
    [HttpGet("export/download/{id:long}"), DisplayName("心忆轻训科研导出下载")]
    [XyAuthorize(XyRole.Research)]
    public async Task<FileResult> DownloadExport(long id)
    {

        var exportJob = await _exportRep.GetByIdAsync(id) ?? throw Oops.Oh("导出任务不存在");
        await EnsureResearchProjectAccess(exportJob.ProjectId);

        // 审阅报告 review-2 P0-1：对象级授权——个人数据访问请求文件严禁经科研通道下载，
        // 无论任务状态与项目权限如何（兼容存量 Purpose 未回填的前缀任务）。
        if (!XyExportPurposeGuard.IsResearchChannelAllowed(exportJob.Purpose, exportJob.DatasetType))
            throw Oops.Oh("该导出文件不属于科研导出通道，不能下载");
        AssertExportDownloadable(exportJob);

        // 客户端断开连接时中止文件读取与解密（RequestAborted 贯穿下载链路）
        var requestAborted = App.HttpContext?.RequestAborted ?? CancellationToken.None;
        XyExportDownloadStream? download = null;
        XyExportDownloadLog? downloadLog = null;
        var ownershipTransferred = false;
        try
        {
            download = await ReadExportForDownload(exportJob, requestAborted);

            // 审阅报告 P0-2：验签通过只记 Started；终态 Completed/Aborted 由下载追踪流
            // 在流传输结束（读到 EOF / 中途关闭）时回写，客户端无法伪造"下载完成"。
            downloadLog = await _downloadLogRep.AsInsertable(new XyExportDownloadLog
            {
                ExportJobId = id,
                DownloadUserId = _accessGuard.UserId,
                DownloadTime = DateTime.Now,
                // 审阅报告 P1-5：只读 ForwardedHeaders 中间件处理后的 RemoteIpAddress，不信原始 XFF 头
                IpAddress = App.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                Status = XyExportDownloadStatusEnum.Started
            }).ExecuteReturnEntityAsync();

            await WriteAudit("ExportDownload", exportJob.ProjectId, string.Format("科研端下载导出文件：ExportJobId={0}", id));

            // 流式响应：XYENC3 分块边解密边下发，避免全量明文驻留内存（P1-OOM）
            var trackedContent = new XyExportDownloadTrackingStream(download.Content, downloadLog.Id, _scopeFactory, _logger);
            var result = new FileStreamResult(trackedContent, download.ContentType) { FileDownloadName = download.FileName };
            ownershipTransferred = true;
            return result;
        }
        catch
        {
            // 在 ASP.NET 接管流之前发生异常时，必须由当前方法释放解密流并终结 Started。
            if (!ownershipTransferred)
            {
                if (download is not null) await DisposeDownloadContentAsync(download);
                if (downloadLog is not null) await AbortDownloadLogAsync(downloadLog.Id);
            }

            throw;
        }
    }

    /// <summary>
    /// 下载前状态守卫：审批、生成、过期三类失败都直接阻断。
    /// </summary>
    private static void AssertExportDownloadable(XyExportJob exportJob)
    {
        if (exportJob.Status != XyReviewStatusEnum.Completed || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("导出任务尚未生成完成，不能下载");
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value < DateTime.Now)
            throw Oops.Oh("导出文件已过期，请重新申请");
    }

    private static async Task<XyExportDownloadStream> ReadExportForDownload(XyExportJob exportJob, CancellationToken cancellationToken)
    {
        try
        {
            // XYENC3/XYENC2 必须用写入时的同一 AAD 验签；XYENC1 遗留文件由解密层忽略 AAD。
            // XYENC3 先全量验签（pre-verify）再返回流式解密句柄，保证"验签成功才记下载审计"的语义不变。
            return await XyExportFileStore.OpenVerifiedDownloadAsync(
                exportJob.FileUrl, cancellationToken, XyExportJobWorker.BuildAssociatedData(exportJob));
        }
        catch (FileNotFoundException)
        {
            throw Oops.Oh("导出文件不存在或已清理，请重新申请");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            throw Oops.Oh("导出文件不可读取，请联系管理员复核");
        }
    }

    // 下载前置补偿：流所有权移交 ASP.NET 之前发生异常时，由本方法释放解密流，避免解密句柄与缓冲泄漏。
    private async Task DisposeDownloadContentAsync(XyExportDownloadStream download)
    {
        try
        {
            // 释放解密流的底层流句柄与缓冲区，防止下载前置失败路径泄漏文件资源。
            await download.Content.DisposeAsync();
        }
        catch (Exception ex)
        {
            // 释放失败仅告警不抛出：资源清理异常不得掩盖下载主异常，审计终态由调用方继续兜底。
            _logger.LogWarning(ex, "心忆科研导出下载前置失败，解密流释放失败");
        }
    }

    // 下载审计终态补偿：把 Started 记录回写为 Aborted，与 Completed 共同构成服务端权威终态，客户端无法伪造"下载完成"。
    private async Task AbortDownloadLogAsync(long logId)
    {
        try
        {
            // 仅终结仍处于 Started 的记录：条件更新幂等防并发，已写 Completed 的权威证据不被覆盖。
            await _downloadLogRep.AsUpdateable()
                .SetColumns(u => new XyExportDownloadLog
                {
                    Status = XyExportDownloadStatusEnum.Aborted,
                    CompletedTime = DateTime.Now
                })
                .Where(u => u.Id == logId && u.Status == XyExportDownloadStatusEnum.Started)
                .ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            // 审计回写失败仅告警：下载主异常优先向外传播，终态补偿失败不阻断主错误处理链。
            _logger.LogWarning(ex, "心忆科研导出下载 Started 终结失败 LogId={LogId}", logId);
        }
    }
}
